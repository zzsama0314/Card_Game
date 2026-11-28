namespace Game.EditorTools
{
using Game.Core;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time migration tool that turns the old hardcoded card list into
/// CardDefinition assets plus a CardLibrary registry.
/// Add or edit cards through the generated assets afterwards.
/// </summary>
public static class CardAssetBuilder
{
    private const string CardFolder = "Assets/Data/Cards";
    private const string LibraryFolder = "Assets/Resources";
    private const string LibraryPath = LibraryFolder + "/CardLibrary.asset";

    private class CardSeed
    {
        public string id;
        public string name;
        public string description;
        public CardType cardType;
        public int cost;
        public int power;
        public int health;
        public string[] keywords;
        public SpellEffectType spellEffect;
        public SpellTargetType spellTarget;
        public int effectValue;
        public int supportAttackBonus;
        public int supportHealthBonus;
        public int frenzyBonus;
        public int deathrattleDraw;
    }

    private static readonly CardSeed[] Seeds =
    {
        new CardSeed { id = "infiltrator", name = "渗透者", cost = 1, power = 1, health = 2, cardType = CardType.Creature, keywords = new[] { "Tenacious" }, description = "不屈：受到致命伤害时留下1点生命。" },
        new CardSeed { id = "firewall_ghost", name = "防火墙幽灵", cost = 1, power = 0, health = 3, cardType = CardType.Creature, keywords = new[] { "Guard" }, description = "守护：敌方必须优先攻击此生物。" },
        new CardSeed { id = "data_worm", name = "数据蠕虫", cost = 1, power = 2, health = 1, cardType = CardType.Creature, keywords = new[] { "Deathrattle" }, deathrattleDraw = 1, description = "亡语：死亡时抽一张牌。" },
        new CardSeed { id = "emp", name = "电磁脉冲", cost = 1, cardType = CardType.Spell, keywords = new[] { "选择一个敌方路线" }, description = "对一个敌方生物造成2点伤害。", spellEffect = SpellEffectType.DamageEnemyCreature, spellTarget = SpellTargetType.EnemyCreature, effectValue = 2 },
        new CardSeed { id = "data_raider", name = "数据劫掠者", cost = 2, power = 2, health = 2, cardType = CardType.Creature, keywords = new[] { "Support" }, supportAttackBonus = 1, description = "支援：进场时给同路一个友方生物+1攻击。" },
        new CardSeed { id = "algorithm_apprentice", name = "算法学徒", cost = 2, power = 1, health = 3, cardType = CardType.Creature, keywords = new[] { "Support" }, supportHealthBonus = 1, description = "支援：进场时给同路友方生物+1生命。" },
        new CardSeed { id = "vulnerability_scanner", name = "漏洞扫描器", cost = 2, power = 2, health = 1, cardType = CardType.Creature, keywords = new[] { "Charge" }, description = "突袭：进场时立即攻击一次。" },
        new CardSeed { id = "overload_protocol", name = "过载协议", cost = 1, cardType = CardType.Spell, description = "本回合获得2点额外能量。", spellEffect = SpellEffectType.GainEnergy, spellTarget = SpellTargetType.None, effectValue = 2 },
        new CardSeed { id = "code_berserker", name = "代码狂战士", cost = 3, power = 3, health = 3, cardType = CardType.Creature, keywords = new[] { "Frenzy" }, frenzyBonus = 2, description = "狂暴：攻击时获得+2攻击直到回合结束。" },
        new CardSeed { id = "network_sentinel", name = "网络哨兵", cost = 3, power = 2, health = 4, cardType = CardType.Creature, keywords = new[] { "Guard" }, description = "守护：敌方必须优先攻击此生物。" },
        new CardSeed { id = "pulse_scan", name = "脉冲扫描", cost = 3, cardType = CardType.Spell, keywords = new[] { "目标路线" }, description = "消灭一路所有力量≤2的敌方生物。", spellEffect = SpellEffectType.DestroyWeakEnemyLane, spellTarget = SpellTargetType.Lane, effectValue = 2 },
        new CardSeed { id = "system_reset", name = "系统重置", cost = 3, cardType = CardType.Spell, keywords = new[] { "目标路线" }, description = "将一路所有生物移回其拥有者手牌。", spellEffect = SpellEffectType.ReturnLaneToHands, spellTarget = SpellTargetType.Lane },
        new CardSeed { id = "siege_titan", name = "攻城泰坦", cost = 4, power = 4, health = 5, cardType = CardType.Creature, keywords = new[] { "Guard" }, description = "守护：敌方必须优先攻击此生物。" },
        new CardSeed { id = "darknet_mercenary", name = "暗网雇佣兵", cost = 4, power = 5, health = 3, cardType = CardType.Creature, keywords = new[] { "Charge" }, description = "突袭：进场时立即攻击一次。" },
        new CardSeed { id = "data_storm", name = "数据风暴", cost = 4, cardType = CardType.Spell, description = "对敌方所有生物造成1点伤害。", spellEffect = SpellEffectType.DamageAllEnemies, spellTarget = SpellTargetType.None, effectValue = 1 },
        new CardSeed { id = "zero_day", name = "零日漏洞", cost = 5, cardType = CardType.Spell, keywords = new[] { "选择一个敌方路线" }, description = "消灭一个敌方生物。", spellEffect = SpellEffectType.DestroyEnemyCreature, spellTarget = SpellTargetType.EnemyCreature },
        new CardSeed { id = "firewall_overseer", name = "防火墙主宰", cost = 6, power = 7, health = 7, cardType = CardType.Creature, keywords = new[] { "Guard", "Tenacious" }, description = "守护，不屈：难以击杀的终极防线。" },
        new CardSeed { id = "quantum_singularity", name = "量子奇点", cost = 6, power = 8, health = 6, cardType = CardType.Creature, keywords = new[] { "Frenzy" }, frenzyBonus = 3, description = "狂暴：攻击时获得+3攻击直到回合结束。" },
        new CardSeed { id = "matrix_rebuild", name = "矩阵重组", cost = 4, cardType = CardType.Spell, description = "抽2张牌。", spellEffect = SpellEffectType.DrawCards, spellTarget = SpellTargetType.None, effectValue = 2 },
        new CardSeed { id = "overmind_command", name = "主脑指令", cost = 5, cardType = CardType.Spell, description = "将敌方力量最高的生物移回手牌。", spellEffect = SpellEffectType.ReturnStrongestEnemy, spellTarget = SpellTargetType.None }
    };

    private static readonly string[] DefaultDeckIds =
    {
        "infiltrator",
        "data_raider",
        "algorithm_apprentice",
        "vulnerability_scanner",
        "code_berserker",
        "network_sentinel",
        "siege_titan",
        "firewall_overseer"
    };

    [MenuItem("2047/Rebuild Card Library")]
    public static void BuildAll()
    {
        EnsureFolder(CardFolder);
        EnsureFolder(LibraryFolder);

        List<CardDefinition> definitions = new List<CardDefinition>();
        foreach (CardSeed seed in Seeds)
        {
            string path = $"{CardFolder}/Card_{seed.id}.asset";
            CardDefinition definition = AssetDatabase.LoadAssetAtPath<CardDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<CardDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }

            definition.cardId = seed.id;
            definition.displayName = seed.name;
            definition.description = seed.description;
            definition.cardType = seed.cardType;
            definition.cost = seed.cost;
            definition.power = seed.power;
            definition.health = seed.health;
            definition.keywords = new List<string>(seed.keywords ?? new string[0]);
            definition.spellEffect = seed.spellEffect;
            definition.spellTarget = seed.spellTarget;
            definition.effectValue = seed.effectValue;
            definition.supportAttackBonus = seed.supportAttackBonus;
            definition.supportHealthBonus = seed.supportHealthBonus;
            definition.frenzyBonus = seed.frenzyBonus;
            definition.deathrattleDraw = seed.deathrattleDraw;
            EditorUtility.SetDirty(definition);
            definitions.Add(definition);
        }

        CardLibrary library = AssetDatabase.LoadAssetAtPath<CardLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<CardLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        List<CardLibrary.DeckEntry> deck = new List<CardLibrary.DeckEntry>();
        foreach (string id in DefaultDeckIds)
            deck.Add(new CardLibrary.DeckEntry { cardId = id, copies = 3 });

        library.SetContent(definitions, deck);
        EditorUtility.SetDirty(library);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        CardCatalog.ResetCache();

        List<string> errors = library.Validate();
        foreach (string error in errors)
            Debug.LogError($"[CardAssetBuilder] {error}");

        Debug.Log(
            $"[CardAssetBuilder] Built {definitions.Count} card assets and " +
            $"{library.CreateDefaultDeck().Count} default deck cards at {LibraryPath}.");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
}
