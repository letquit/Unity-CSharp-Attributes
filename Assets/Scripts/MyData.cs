using UnityEngine;

/// <summary>
/// 【属性 #8: CreateAssetMenu】
/// 作用：在 Unity Editor 的 Assets > Create 菜单中注册此 ScriptableObject 类型。
/// 
/// 💡 进阶要点：
/// - 无参数版本使用默认路径和名称（通常在根目录，名为 "My Data"）
/// - 生产代码应始终指定完整参数以组织项目结构：
///   [CreateAssetMenu(fileName = "NewGameData", menuName = "Game/Data/GameData", order = 100)]
/// - order 值越小越靠上，建议按模块分组规划 order 区间
/// 
/// ⚠️ 注意：此属性仅影响编辑器菜单，不影响运行时行为或序列化格式。
/// </summary>
[CreateAssetMenu]

/// <summary>
/// 【属性 #9: PreferBinarySerialization】（当前被注释）
/// 作用：强制 Unity 以二进制 YAML 格式而非文本 YAML 格式序列化此资产。
/// 
/// 💡 为什么它被注释掉？——这正是教学意图所在：
/// 
/// ✅ 启用二进制序列化的优势：
///    - 文件体积减少 30%~70%（尤其对 int[]/float[] 等数组字段效果显著）
///    - 加载速度提升（跳过 YAML 解析器，直接内存映射）
///    - Git diff 噪音消除（二进制文件不产生逐行变更）
/// 
/// ❌ 启用二进制序列化的代价：
///    - 丧失人工可读性：无法用文本编辑器查看/手动修复损坏的资产
///    - Git merge 冲突不可解：只能选 ours/theirs，不能手动合并
///    - 调试困难：无法通过 grep 搜索资产内容
///    - 团队协作摩擦：美术/策划无法用 Beyond Compare 等工具审查变更
/// 
/// 🎯 决策框架（何时取消注释）：
///    ✔ 纯数值配置表（关卡数据、平衡参数、LOD 阈值）→ 启用
///    ✔ 大型数组/网格数据（地形高度图、动画曲线采样点）→ 启用
///    ✘ 需要频繁人工审查的设计文档型资产 → 保持文本格式
///    ✘ 多人协作编辑同一资产的场景 → 保持文本格式
///    ✘ 开发早期、数据结构尚未稳定阶段 → 保持文本格式
/// 
/// ⚠️ 关键限制：
/// - 仅影响 .asset 文件，不影响 Prefab/Scene 的序列化格式
/// - 切换格式后需重新保存资产才生效（不会自动转换已有文件）
/// - Unity 2020.3+ 才支持，旧版本忽略此属性
/// </summary>
// [PreferBinarySerialization]
public class MyData : ScriptableObject
{
    /// <summary>
    /// 整数数组字段 —— 特意选择此类型以最大化展示二进制序列化的收益。
    /// 
    /// 💡 序列化格式对比（以 1000 个 int 为例）：
    /// 文本 YAML: ~15KB（每个数字占 4-10 字符 + 换行 + 缩进）
    /// 二进制:     ~4KB（原始 4 bytes/int，几乎零开销）
    /// 
    /// ⚠️ 若改为 string[] 或 List<CustomClass>，二进制优势会缩小但仍存在。
    /// 若改为单个 int/bool，两种格式差异可忽略不计。
    /// 
    /// 🔧 性能验证方法：
    /// 1. 创建含 10000 元素的测试资产
    /// 2. 分别以文本/二进制保存，对比文件大小
    /// 3. 用 Profiler 测量 Resources.Load / Addressables.LoadAsset 耗时
    /// 4. 在目标平台（尤其移动端）验证实际加载帧率影响
    /// </summary>
    public int[] values;
}