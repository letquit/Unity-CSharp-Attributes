using System;
using System.Reflection;
using JetBrains.Annotations; // 提供 [NotNull], [CanBeNull] 等 ReSharper/Rider 契约注解

/// <summary>
/// Type 反射扩展工具类。
/// 
/// 💡 设计定位：
/// 为 Unity Editor 扩展、自定义序列化器、数据绑定框架提供
/// "点分路径"字段解析能力（如 "player.inventory.items[0].name"）。
/// 这是 Inspector 自定义绘制、SerializedProperty 替代方案的基础设施。
/// </summary>
public static class TypeExtensions
{
    /// <summary>
    /// 【属性 #5: NotNull vs CanBeNull 的教学锚点】
    /// 
    /// 🔀 两个版本的语义对比：
    /// 
    /// [CanBeNull] 版本（被注释）：
    ///   - 契约声明："type 参数允许为 null，调用方无需预检查"
    ///   - 与方法体第一行 `if (type == null) return null` 逻辑一致
    ///   - IDE 不会在传入可能为 null 的变量时报警告
    ///   - ✅ 诚实反映了方法的实际行为
    /// 
    /// [NotNull] 版本（当前生效）：
    ///   - 契约声明："type 参数不应为 null，传入 null 是调用方错误"
    ///   - ⚠️ 但方法体仍然有 `if (type == null) return null` 防御性检查！
    ///   - IDE 会在传入可能为 null 的变量时显示警告
    ///   - ❌ 契约与实现存在矛盾：声称 NotNull 却静默处理了 null
    /// 
    /// 🎯 教学意图：
    /// 展示"契约优先"vs"防御优先"的设计哲学冲突。
    /// 中高级开发者应意识到：
    ///   - [NotNull] + 防御性检查 = 混合策略（推荐用于公共 API）
    ///   - [CanBeNull] + 防御性检查 = 完全宽容策略（适合工具库内部）
    ///   - [NotNull] + throw ArgumentNullException = 严格契约策略（适合框架边界）
    /// 选择哪种取决于 API 的使用场景和团队约定，没有绝对正确答案。
    /// 
    /// ⚠️ 重要提醒：
    /// JetBrains 注解仅影响 IDE 静态分析，不产生任何运行时代码。
    /// 它们不是 C# 8+ nullable reference types (string?)，后者由编译器强制执行。
    /// 两者可以共存且互补：JetBrains 注解提供更丰富的语义（如 [ItemNotNull]）。
    /// </summary>
    // public static FieldInfo GetFieldViaPath([CanBeNull] this Type type, string path)
    public static FieldInfo GetFieldViaPath([NotNull] this Type type, string path)
    {
        // 防御性检查：即使契约声明 [NotNull]，仍保护免受 NRE
        // ⚠️ 这正是上述"契约与实现矛盾"的体现
        if (type == null) return null;
        if (string.IsNullOrEmpty(path)) return null;

        var parent = type;
        // ⚠️ 冗余首次查找：此处用完整 path 调用 GetField，
        // 但下方循环会从 paths[0] 重新开始逐段查找。
        // 当 path 包含 '.' 时，此行结果必然为 null（GetField 不支持点分路径），
        // 仅对无嵌套的单级路径有效。可安全删除此两行。
        var fi = parent.GetField(path, GetBindingFlags());
        var paths = path.Split('.');

        for (var i = 0; i < paths.Length; i++)
        {
            // 向上遍历继承链查找字段
            while (true)
            {
                fi = parent.GetField(paths[i], GetBindingFlags());
                if (fi == null)
                {
                    // 当前类型未找到，尝试基类
                    if (parent.BaseType != null)
                    {
                        parent = parent.BaseType;
                        continue; // 继续 while 循环，在基类中重试
                    }
                    // 已到达 object 仍未找到，退出 while
                }

                break; // 找到字段或耗尽继承链，退出 while
            }

            // 当前路径段在所有基类中都未找到 → 路径无效
            if (fi == null) return null;

            // ═══════════════════════════════════════
            // 数组/泛型穿透逻辑 —— 本方法的核心难点
            // ═══════════════════════════════════════

            if (fi.FieldType.IsArray)
            {
                // 数组元素类型作为下一段的起始类型
                parent = fi.FieldType.GetElementType();
                // ⚠️ i += 2 的隐含约定：
                // 假设路径格式为 "items[0].name"，Split('.') 后得到 ["items[0]", "name"]
                // 但此代码并未解析 "[0]" 索引！它只是跳过下一个 token。
                // 这意味着 "items.name" 和 "items[0].name" 行为相同，
                // 索引信息被完全忽略。这对类型解析是正确的（元素类型与索引无关），
                // 但对调用方而言可能造成"索引被识别了"的错误印象。
                i += 2;
                continue;
            }

            if (fi.FieldType.IsGenericType)
            {
                // 取第一个泛型参数作为下一段起始类型
                // ⚠️ 仅处理单参数泛型（List<T>, Dictionary<TKey,TValue> 取 TKey）
                // Dictionary<K,V> 会错误地取 K 而非 V，多参数泛型需要额外约定
                parent = fi.FieldType.GetGenericArguments()[0];
                i += 2; // 同上，跳过下一个 token
                continue;
            }

            // 普通字段：直接使用字段类型继续解析
            parent = fi.FieldType;
        }

        return fi;
    }

    /// <summary>
    /// 统一反射绑定标志配置。
    /// 
    /// 💡 FlattenHierarchy 的作用：
    /// 使 GetField 能查找到基类的 public/protected static 成员。
    /// 但对于 instance 成员，FlattenHierarchy 无效——
    /// 这就是上方 while 循环手动遍历 BaseType 的原因。
    /// 
    /// ⚠️ 潜在改进：
    /// 若只需查找 instance 字段，可移除 FlattenHierarchy 减少搜索范围。
    /// 若需支持 static 字段路径解析，当前 while 循环逻辑不完整
    /// （static 字段不属于特定实例的类型链）。
    /// </summary>
    private static BindingFlags GetBindingFlags()
    {
        return BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy;
    }
}