using System;
using System.Reflection;
using JetBrains.Annotations;       // 提供 [UsedImplicitly] 等 ReSharper/Rider 分析属性
using UnityEngine;
using UnityEngine.Scripting;     // 提供 [Preserve]，Unity IL2CPP 链接器专用
using KBCore.Refs;               // 第三方库，提供 [Child]/[Parent]/[Self] 等引用验证属性

/// <summary>
/// 【属性 #1: InspectorName】
/// 作用：自定义枚举值在 Unity Inspector 中的显示名称，而不改变代码中的标识符。
/// 
/// 💡 进阶要点：
/// - 仅影响编辑器显示，序列化值仍为底层整数（UInt16=1, UInt32=2）
/// - 支持富文本标签（如 "<b>32 bits</b>"），但部分 Unity 版本渲染不稳定
/// - 替代方案：[EnumMember(Value = "32 bits")] 用于 JSON 序列化时的名称映射，两者互不干扰
/// </summary>
public enum ModelImporterIndexFormat
{
    Auto = 0,
    
    [InspectorName("16 bits")]   // Inspector 显示 "16 bits" 而非 "UInt16"
    UInt16 = 1,
    
    [InspectorName("32 bits")]   // Inspector 显示 "32 bits" 而非 "UInt32"
    UInt32 = 2
}

/// <summary>
/// 【属性 #2: SelectionBase】
/// 作用：当场景视图点击该对象的子级时，Unity 自动选择此父对象作为选择基准。
/// 
/// 💡 典型场景：
/// - 预制体根节点（如角色控制器、车辆）
/// - 复合对象容器（子 Mesh/Collider 不应被单独选中编辑）
/// - 配合 [ExecuteAlways] 可在编辑模式下持续生效
/// 
/// ⚠️ 注意：仅影响 Scene View 拾取行为，不影响 Hierarchy 点击或 API 选择。
/// </summary>
// [DefaultExecutionOrder(1000)]  // 【备选属性】控制脚本执行优先级，此处注释仅作教学展示
[SelectionBase]
public class Example : ValidatedMonoBehaviour  // KBCore.Refs 提供的基类，内置引用验证基础设施
{
    /// <summary>
    /// 使用上方定义的枚举，Inspector 中将显示友好的 "16 bits"/"32 bits" 选项。
    /// </summary>
    public ModelImporterIndexFormat indexFormat;

    /// <summary>
    /// 【属性 #3: Child (KBCore.Refs)】
    /// 作用：声明此引用必须指向当前 GameObject 的子级组件。
    /// 
    /// 💡 对比其他验证属性（均被注释以供教学对比）：
    /// - [Parent]: 引用必须在父级链上
    /// - [Self]: 引用必须是自身组件
    /// - [Anywhere]: 无层级限制（等同于普通 [SerializeField]）
    /// 
    /// ⚠️ 运行时安全机制：
    /// ValidatedMonoBehaviour 基类会在 OnValidate/ Awake 时自动调用 ValidateRefs()，
    /// 若 animator 不在子级中，将在 Console 输出明确错误而非静默返回 null。
    /// 这比手动编写 if(animator == null) 检查更声明式、更不易遗漏。
    /// </summary>
    [SerializeField, Child] private Animator animator;
    // [SerializeField, Parent] private Animator animator;   // 备选：父级查找
    // [SerializeField, Self] private Animator animator;     // 备选：自身查找
    // [SerializeField, Anywhere] private Animator animator; // 备选：无限制

    // private void OnValidate() => this.ValidateRefs(); 
    // ↑ ValidatedMonoBehaviour 已内置此逻辑，无需手动重写。
    //   若继承普通 MonoBehaviour 则需取消注释此行。

    /// <summary>
    /// ⚠️ 故意演示的反模式：对 null 调用扩展方法。
    /// GetFieldViaPath 是 KBCore 的反射扩展，但 ((Type)null) 将导致 NullReferenceException。
    /// 此行存在的教学目的：展示"即使有属性保护，运行时 null 仍是致命问题"，
    /// 强调 [NotNull] / [Child] 等属性的价值在于预防而非事后补救。
    /// </summary>
    private FieldInfo nullFieldInfo = ((Type)null).GetFieldViaPath("transform.position");

    private void Start()
    {
        // 通过反射调用 LoadData —— 这正是下方 [Preserve] 和 [UsedImplicitly] 存在的原因。
        // 若无这两个属性，IL2CPP 构建会剥离该方法，ReSharper 会标记其为未使用代码。
        typeof(Example).GetMethod("LoadData")?.Invoke(this, null);
    }

    /// <summary>
    /// 【属性 #4: Preserve】
    /// 作用：告诉 Unity IL2CPP 链接器"不要剥离此方法"，即使静态分析认为它未被调用。
    /// 
    /// 💡 关键区别：
    /// - [Preserve]: 运行时保护（防止 IL2CPP stripping），影响构建产物大小和功能完整性
    /// - [UsedImplicitly]: 开发时保护（抑制 IDE 警告），不影响构建
    /// - 两者通常需要同时使用：一个保构建，一个保开发体验
    /// 
    /// ⚠️ 常见陷阱：
    /// 仅加 [UsedImplicitly] 不加 [Preserve] → IDE 无警告但构建后方法消失
    /// 仅加 [Preserve] 不加 [UsedImplicitly] → 构建正常但开发时被标灰误导
    /// </summary>
    [Preserve]
    [UsedImplicitly]
    public void LoadData()
    {
        Debug.Log("This is used via reflection.");
    }
}