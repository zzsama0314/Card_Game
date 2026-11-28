namespace Game.World
{
using Game.Progress;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BattleNpcInteraction : NpcInteractionBase
{
    [Header("Story")]
    public string introSequenceId = StoryContent.GatekeeperIntroId;
    public string afterBattleSequenceId = StoryContent.GatekeeperRecapId;
    public string introSeenFlag = StoryFlags.GatekeeperIntroSeen;
    public string battleWonFlag = StoryFlags.BattleWon;

    [Header("Battle")]
    public string battleSceneName = "BattleScene";

    public override void BeginInteraction(NpcController controller)
    {
        StoryDirector director = StoryDirector.Instance;
        CollectionManager collection = CollectionManager.Instance;
        if (director == null || director.IsPlaying)
        {
            controller.EndInteraction();
            return;
        }

        if (collection != null && collection.HasStoryFlag(battleWonFlag))
        {
            director.Play(
                StoryContent.Get(afterBattleSequenceId),
                null,
                controller.EndInteraction);
            return;
        }

        bool started = director.Play(
            StoryContent.Get(introSequenceId),
            choiceIndex =>
            {
                if (collection != null && !string.IsNullOrEmpty(introSeenFlag))
                    collection.SetStoryFlag(introSeenFlag);

                if (choiceIndex == 0)
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(battleSceneName);
                }
                else
                {
                    controller.EndInteraction();
                }
            });

        if (!started)
            controller.EndInteraction();
    }
}
}
