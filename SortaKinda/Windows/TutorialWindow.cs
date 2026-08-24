using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using KamiLib.Classes;
using KamiLib.Window;

namespace SortaKinda.Windows;

public class TutorialWindow : Window {
    private readonly TabBar tabBar;

    public TutorialWindow() : base("SortaKinda - 使用说明", new Vector2(640.0f, 425.0f)) {

        Flags |= ImGuiWindowFlags.NoScrollbar;
        Flags |= ImGuiWindowFlags.NoScrollWithMouse;

        tabBar = new TabBar("TutorialTabBar", [
            new TutorialAboutTab(),
            new TutorialSortingRules(),
            new TutorialConfiguringInventory(),
            new TutorialAdvancedSorting()
        ]);
    }

    protected override void DrawContents() 
        => tabBar.Draw();

    public override void OnClose() 
        => System.WindowManager.RemoveWindow(this);
}

public class TutorialAboutTab : ITabItem {
    public string Name => "关于";
    
    public bool Disabled => false;
    
    public void Draw() {
        ImGuiHelpers.ScaledDummy(10.0f);
        
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, 10.0f * ImGuiHelpers.GlobalScale));
        
        ImGui.TextWrapped(AboutText);
        
        ImGui.PopStyleVar();
    }

    private const string AboutText = "欢迎使用 SortaKinda！这是一个高度可定制的背包整理工具。\n" +
                                     "你可以精确指定物品应当长期放在哪些背包区域。\n\n" +
                                     "SortaKinda 与游戏内置的 isort 功能无关，也不会调用它。\n" +
                                     "启用本插件后，其他整理系统可能会与它产生冲突。\n\n" +
                                     "常规设置中提供了自动整理触发条件，可以在游戏过程中持续维护背包顺序。\n\n" +
                                     "偶尔可能无法立即捕获某些变化；不用担心，后续触发条件通常会自动修正排序。";
}

public class TutorialSortingRules : ITabItem {
    public string Name => "排序规则";
    
    public bool Disabled => false;
    
    public void Draw() {
        ImGuiHelpers.ScaledDummy(10.0f);
        
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, 10.0f * ImGuiHelpers.GlobalScale));
        
        ImGui.TextWrapped(SortingRulesHelp);
        
        ImGui.PopStyleVar();
    }

    private const string SortingRulesHelp = "排序规则定义哪些物品可以进入指定的背包槽位。\n" +
                                            "规则显示在配置窗口左侧，新规则会添加到列表底部。\n\n" +
                                            "按住 Shift 和 Control 后点击垃圾桶图标即可删除规则；“未分类”规则不能删除。\n\n" +
                                            "同一规则使用多种过滤器时，物品必须同时满足所有过滤条件。\n\n" +
                                            "例如：物品类型为杂项且稀有度为绿色时，只有同时满足这两个条件的物品才能进入对应槽位。\n\n" +
                                            "不符合任何规则的物品会被移动到背包中的“未分类”区域，因此必须始终保留一些未分类槽位。\n\n" +
                                            "如果物品无法从已分类区域移动到未分类区域，插件会暂时按原分类规则处理该物品。";
}

public class TutorialConfiguringInventory : ITabItem {
    public string Name => "使用规则";
    
    public bool Disabled => false;
    
    public void Draw() {
        ImGuiHelpers.ScaledDummy(10.0f);
        
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, 10.0f * ImGuiHelpers.GlobalScale));
        
        ImGui.TextWrapped(UsingRulesHelp);
        
        ImGui.PopStyleVar();
    }

    private const string UsingRulesHelp = "使用规则前，请先在配置窗口左侧选择一条规则。\n" +
                                          "当前选中的规则旁边会显示实心圆点。\n\n" +
                                          "选择规则后，可以在配置窗口右侧“涂选”背包槽位，槽位不必连续。\n\n" +
                                          "触发整理时，符合规则的物品会被移动到涂选的槽位，并按照规则重新排序。\n" +
                                          "在“排序方式”页签中，可以使用“其次按”添加用于平局处理的附加排序方式。\n" +
                                          "附加排序方式按从上到下的顺序执行，每一项都可以独立设置升序或降序。\n" +
                                          "不符合规则但位于规则槽位中的物品会被移到“未分类”槽位。\n\n" +
                                          "必须始终保留一些标记为“未分类”的背包槽位。";
}

public class TutorialAdvancedSorting : ITabItem {
    public string Name => "高级技巧";
    
    public bool Disabled => false;
    
    public void Draw() {
        ImGuiHelpers.ScaledDummy(10.0f);
        
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, 10.0f * ImGuiHelpers.GlobalScale));
        
        ImGui.TextWrapped(AdvancedTech);

        ImGui.PopStyleVar();
    }

    private const string AdvancedTech = "SortaKinda 会按照固定顺序评估规则，因此同一物品匹配多条规则时，可以让它最终进入指定区域。\n\n" +
                                        "规则从列表顶部的“未分类”开始评估，一直到列表底部；如果物品符合多条规则，列表更靠下的规则最终优先。\n\n" +
                                        "单条规则内部也可以用“其次按”串联多个排序条件，实现多条件排序。\n" +
                                        "例如：物品类型 → 物品 ID → 物品等级，并为每一步独立设置升序或降序。\n\n" +
                                        "可以把通用规则放在列表顶部，把更具体的规则放在底部；匹配更具体规则的物品最终会按照底部规则处理。\n\n" +
                                        "换句话说，规则列表是一套软优先级系统，越靠下的规则优先级越高。";
}
