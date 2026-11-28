namespace Game.Progress
{
using System.Collections.Generic;

public class StoryLine
{
    public string speaker;
    public string text;

    public StoryLine(string speaker, string text)
    {
        this.speaker = speaker;
        this.text = text;
    }
}

public class StoryChoice
{
    public string text;

    public StoryChoice(string text)
    {
        this.text = text;
    }
}

public class StorySequence
{
    public string id;
    public List<StoryLine> lines;
    public List<StoryChoice> choices;

    public StorySequence(string id, List<StoryLine> lines, List<StoryChoice> choices = null)
    {
        this.id = id;
        this.lines = lines;
        this.choices = choices ?? new List<StoryChoice>();
    }
}

public static class StoryFlags
{
    public const string PrologueSeen = "chapter1_prologue_seen";
    public const string GatekeeperIntroSeen = "chapter1_gatekeeper_intro_seen";
    public const string BattleWon = "chapter1_battle_won";
    public const string BattleLost = "chapter1_battle_lost";
    public const string AftermathSeen = "chapter1_aftermath_seen";
    public const string DefeatEchoSeen = "chapter1_defeat_echo_seen";
    public const string RewardIntroSeen = "chapter1_reward_intro_seen";
    public const string RewardClaimed = "chapter1_reward_claimed";
    public const string RewardEpilogueSeen = "chapter1_reward_epilogue_seen";
    public const string ChapterComplete = "chapter1_complete";
}

public static class StoryContent
{
    public const string PrologueId = "chapter1_prologue";
    public const string GatekeeperIntroId = "chapter1_gatekeeper_intro";
    public const string AftermathId = "chapter1_aftermath";
    public const string GatekeeperRecapId = "chapter1_gatekeeper_recap";
    public const string RewardIntroId = "chapter1_reward_intro";
    public const string RewardClaimedId = "chapter1_reward_claimed";
    public const string DefeatEchoId = "chapter1_defeat_echo";

    private static readonly Dictionary<string, StorySequence> Sequences =
        new Dictionary<string, StorySequence>
        {
            {
                PrologueId,
                new StorySequence(PrologueId, new List<StoryLine>
                {
                    new StoryLine("系统", "神经链路重建中…… 7 个身份字节丢失。"),
                    new StoryLine("弥拉", "能听见我吗？你睡了很久。"),
                    new StoryLine("旅者", "这里是哪？我为什么什么都想不起来？"),
                    new StoryLine("弥拉", "节点 07。镜海清洗后的第 11 天。"),
                    new StoryLine("弥拉", "别急着找回名字。有人正在等你，而且她不喜欢迟到。"),
                    new StoryLine("弥拉", "沿着蓝色路标走。找到岚。她会是你的第一道门。")
                })
            },
            {
                GatekeeperIntroId,
                new StorySequence(GatekeeperIntroId, new List<StoryLine>
                {
                    new StoryLine("岚", "停下。你的访问凭证在三年前就注销了。"),
                    new StoryLine("旅者", "三年前？我连昨天都不记得。"),
                    new StoryLine("弥拉", "她没有诈你。她认识以前的你。"),
                    new StoryLine("岚", "记忆校验协议启动。想通过节点，就先证明你还是你。"),
                    new StoryLine("岚", "三条战线。把它们守住，或者被自己的残响吞掉。"),
                    new StoryLine("弥拉", "别担心。你的手还记得怎么战斗。")
                }, new List<StoryChoice>
                {
                    new StoryChoice("接受校验"),
                    new StoryChoice("暂时离开")
                })
            },
            {
                AftermathId,
                new StorySequence(AftermathId, new List<StoryLine>
                {
                    new StoryLine("系统", "节点 07 校验通过。临时访问权限已授予。"),
                    new StoryLine("岚", "你的战斗方式没变。还是喜欢把最危险的东西放在最后。"),
                    new StoryLine("旅者", "你记得以前的我？"),
                    new StoryLine("岚", "记得。但现在的你还没有资格知道全部。"),
                    new StoryLine("弥拉", "拾忆者正在旧档案库等你。她能给你第一批残响卡。"),
                    new StoryLine("岚", "去吧。校准局已经定位到这次战斗了。动作快一点。")
                })
            },
            {
                GatekeeperRecapId,
                new StorySequence(GatekeeperRecapId, new List<StoryLine>
                {
                    new StoryLine("岚", "节点已经为你开放。别在这里浪费时间。"),
                    new StoryLine("岚", "去旧档案库找拾忆者。她说话难听，但给出的东西是真的。")
                })
            },
            {
                RewardIntroId,
                new StorySequence(RewardIntroId, new List<StoryLine>
                {
                    new StoryLine("拾忆者", "别动。你身上的残留数据比活人还吵。"),
                    new StoryLine("旅者", "你认识我？"),
                    new StoryLine("拾忆者", "我认识你删掉的东西。拿一张卡走。剩下的，以后再谈价钱。")
                })
            },
            {
                RewardClaimedId,
                new StorySequence(RewardClaimedId, new List<StoryLine>
                {
                    new StoryLine("拾忆者", "卡牌只是记忆的外壳。真正的东西，等你敢打开它的时候再说。"),
                    new StoryLine("弥拉", "收好吧。校准局的信号越来越近了。")
                })
            },
            {
                DefeatEchoId,
                new StorySequence(DefeatEchoId, new List<StoryLine>
                {
                    new StoryLine("系统", "校验失败。人格完整性 31%。"),
                    new StoryLine("弥拉", "后退。别让节点把你格式化。"),
                    new StoryLine("岚", "这次输了不要紧。下一次，别再让恐惧替你出牌。")
                })
            }
        };

    public static IEnumerable<StorySequence> AllSequences => Sequences.Values;

    public static StorySequence Get(string id)
    {
        return id != null && Sequences.TryGetValue(id, out StorySequence sequence)
            ? sequence
            : null;
    }
}
}
