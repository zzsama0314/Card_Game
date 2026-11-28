namespace Game.Battle
{
using Game.Core;
using System;
using System.Collections.Generic;

public static class HiddenInformationSampler
{
    public static BattleState CreateEnemyObservation(BattleState actualState, int seed)
    {
        BattleState observation = actualState.Clone();
        List<CardData> publicPool = TestCardFactory.CreateAllCards();
        Random random = new Random(seed);

        int hiddenHandCount = actualState.player.hand.Count;
        int hiddenDeckCount = actualState.player.deck.Count;

        observation.player.hand = SampleCards(publicPool, hiddenHandCount, random);
        observation.player.deck = SampleCards(publicPool, hiddenDeckCount, random);
        return observation;
    }

    private static List<CardData> SampleCards(
        List<CardData> publicPool,
        int count,
        Random random)
    {
        List<CardData> sample = new List<CardData>(count);
        for (int i = 0; i < count; i++)
            sample.Add(publicPool[random.Next(publicPool.Count)].Clone());
        return sample;
    }
}
}
