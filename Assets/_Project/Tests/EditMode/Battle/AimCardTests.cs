using System.Collections.Generic;
using System.Linq;
using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Core;
using Corpanimente.Rules.Slots;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Battle
{
    public class AimCardTests
    {
        private CardFactory factory;
        private BattleSystem battle;
        private List<string> log;

        [SetUp]
        public void SetUp()
        {
            factory = new CardFactory();
            StartBattle(100, 100, 100);
        }

        [Test]
        public void ResolveTurn_AimWithGambit_AttackHitsAimedBar(
            [Values(CharacterType.Soul, CharacterType.Body, CharacterType.Mind)] CharacterType owner,
            [Values(EffectKind.AimSoul, EffectKind.AimBody, EffectKind.AimMind)] EffectKind aim)
        {
            PlaceAttack("attack", owner);
            PlaceGambit();
            PlaceFunctional(CreateAim(aim));

            battle.ResolveTurn();

            AssertOnlyHit(GetAimedType(aim));
        }

        [Test]
        public void ResolveTurn_AimWithoutGambit_AttackHitsBarOfOwner(
            [Values(CharacterType.Soul, CharacterType.Body, CharacterType.Mind)] CharacterType owner,
            [Values(EffectKind.AimSoul, EffectKind.AimBody, EffectKind.AimMind)] EffectKind aim)
        {
            PlaceAttack("attack", owner);
            PlaceFunctional(CreateAim(aim));

            battle.ResolveTurn();

            AssertOnlyHit(owner);
        }

        [Test]
        public void ResolveTurn_GambitWithoutAim_AttackHitsBarOfOwner()
        {
            PlaceAttack("attack", CharacterType.Soul);
            PlaceGambit();

            battle.ResolveTurn();

            AssertOnlyHit(CharacterType.Soul);
        }

        [Test]
        public void ResolveTurn_Gambit_NeverAttacks()
        {
            // Even with a damage effect and an added attack.
            PlaceGambit(Damage());
            PlaceFunctional(CreateFunctional("more_attacks", 3, new FakeEffectDefinition(EffectKind.AddAttacks, 1)));
            PlaceFunctional(CreateAim(EffectKind.AimBody));

            battle.ResolveTurn();

            AssertBars(100, 100, 100);
            CollectionAssert.IsEmpty(log);
        }

        [Test]
        public void ResolveTurn_FunctionalDamage_KeepsBarOfOwner()
        {
            PlaceGambit();
            PlaceFunctional(CreateAim(EffectKind.AimBody));
            PlaceFunctional(CreateFunctional("functional", 3, Damage()));

            battle.ResolveTurn();

            AssertOnlyHit(CharacterType.Mind);
        }

        [Test]
        public void ResolveTurn_AimedBarIsEmpty_AttackHasNoTarget()
        {
            StartBattle(100, 10, 100);
            PlaceAttack("attack", CharacterType.Soul);
            PlaceGambit();
            PlaceFunctional(CreateAim(EffectKind.AimBody));

            battle.ResolveTurn();
            battle.ResolveTurn();

            AssertBars(100, 0, 100);
        }

        [Test]
        public void ResolveTurn_AimIsOver_AttackHitsBarOfOwnerAgain()
        {
            PlaceAttack("attack", CharacterType.Soul);
            PlaceGambit();
            PlaceFunctional(CreateAim(EffectKind.AimBody, 1));

            battle.ResolveTurn();
            battle.ResolveTurn();

            AssertBars(90, 90, 100);
        }

        [Test]
        public void ResolveTurn_AimIsOver_LeavesItsSlot()
        {
            CardSlot slot = PlaceFunctional(CreateAim(EffectKind.AimBody, 1));

            battle.ResolveTurn();

            Assert.IsTrue(slot.IsEmpty);
            Assert.AreEqual(1, battle.DiscardPile.Count);
        }

        [Test]
        public void ResolveTurn_AimedNazarAttack_LeavesCharges()
        {
            PlaceNazarAttack(3);
            PlaceGambit();
            PlaceFunctional(CreateAim(EffectKind.AimBody));

            battle.ResolveTurn();

            Assert.AreEqual(3, battle.Enemies[0].Nazar.Count);
            AssertOnlyHit(CharacterType.Body);
        }

        [Test]
        public void ResolveTurn_AimedNazarAttack_GetsJinxBonus()
        {
            // 3 charges times 2 add 6 to the 10 damage.
            PlaceNazarAttack(3);
            PlaceGambit();
            PlaceFunctional(CreateAim(EffectKind.AimBody));
            PlaceFunctional(CreateFunctional("jinx", 3, new FakeEffectDefinition(EffectKind.NazarDamage, 2)));

            battle.ResolveTurn();

            AssertBars(100, 84, 100);
        }

        [TestCase(EffectKind.AimMind)]
        [TestCase(EffectKind.AimBody)]
        public void Place_SecondAim_RejectsWithCardConflict(EffectKind secondAim)
        {
            PlaceFunctional(CreateAim(EffectKind.AimBody));
            CardInstance second = CreateAim(secondAim);
            battle.Hand.Add(second);

            CommandResult result = battle.Request(new PlaceCardCommand(second, second.Owner, FunctionalSlot(1)));

            Assert.AreEqual(RejectReason.CardConflict, result.Reason);
            Assert.IsTrue(battle.Hand.Contains(second));
        }

        [Test]
        public void Place_TwoAimsInOneTurn_OnlyFirstIsPlaced()
        {
            CardInstance first = CreateAim(EffectKind.AimBody);
            CardInstance second = CreateAim(EffectKind.AimMind);
            battle.Hand.Add(first);
            battle.Hand.Add(second);
            var reason = RejectReason.None;
            battle.Events.CommandRejected += result => reason = result.Reason;

            battle.Request(new PlaceCardCommand(first, first.Owner, FunctionalSlot(0)));
            battle.Request(new PlaceCardCommand(second, second.Owner, FunctionalSlot(1)));
            battle.ResolveTurn();

            Assert.AreEqual(RejectReason.CardConflict, reason);
            Assert.AreSame(first, FunctionalSlot(0).Occupant);
            Assert.IsTrue(battle.Hand.Contains(second));
        }

        [TestCase(EffectKind.AimSoul)]
        [TestCase(EffectKind.AimBody)]
        [TestCase(EffectKind.AimMind)]
        public void Remove_Aim_RejectsWithCardLocked(EffectKind aim)
        {
            CardInstance card = CreateAim(aim);
            CardSlot slot = PlaceFunctional(card);

            CommandResult result = battle.Request(new RemoveCardCommand(slot));

            Assert.AreEqual(RejectReason.CardLocked, result.Reason);
            Assert.AreSame(card, slot.Occupant);
        }

        [Test]
        public void ResolveTurn_Aim_TriggersOnceBeforeFirstChangedAttack()
        {
            // The type of the Body attack does not change, so the Aim card comes after it.
            PlaceAttack("body", CharacterType.Body);
            PlaceAttack("soul", CharacterType.Soul);
            PlaceAttack("mind", CharacterType.Mind);
            PlaceGambit();
            PlaceFunctional(CreateAim(EffectKind.AimBody));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "body triggered 0", "aim triggered 1", "soul triggered 2", "mind triggered 3" }, log);
        }

        [Test]
        public void ResolveTurn_AimChangesNoAttack_DoesNotTrigger()
        {
            PlaceAttack("body", CharacterType.Body);
            PlaceGambit();
            PlaceFunctional(CreateAim(EffectKind.AimBody));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "body triggered 0" }, log);
        }

        [Test]
        public void ResolveTurn_AimWithoutGambit_DoesNotTrigger()
        {
            PlaceAttack("soul", CharacterType.Soul);
            PlaceFunctional(CreateAim(EffectKind.AimBody));

            battle.ResolveTurn();

            CollectionAssert.AreEqual(new[] { "soul triggered 0" }, log);
        }

        // Helpers

        // One enemy that never acts, with the given health bars.
        private void StartBattle(int soulHealth, int bodyHealth, int mindHealth)
        {
            battle = new BattleSystem(new BattleSetup(
                new[]
                {
                    new Character(CharacterType.Soul, 100),
                    new Character(CharacterType.Body, 100),
                    new Character(CharacterType.Mind, 100)
                },
                new FakeEncounterDefinition(
                    "encounter_test", new FakeEnemyDefinition("enemy_test", soulHealth, bodyHealth, mindHealth)),
                new SeededRandom(1), 4, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();

            log = new List<string>();
            battle.Events.CardTriggered += (card, order) => log.Add($"{card.Definition.Id} triggered {order}");
            battle.Events.CardTriggerFailed += (card, order) => log.Add($"{card.Definition.Id} failed {order}");
        }

        private static CharacterType GetAimedType(EffectKind aim)
        {
            if (aim == EffectKind.AimSoul)
            {
                return CharacterType.Soul;
            }

            return aim == EffectKind.AimBody ? CharacterType.Body : CharacterType.Mind;
        }

        // Every attack in these tests has 10 damage.
        private void AssertOnlyHit(CharacterType type)
        {
            AssertBars(
                type == CharacterType.Soul ? 90 : 100,
                type == CharacterType.Body ? 90 : 100,
                type == CharacterType.Mind ? 90 : 100);
        }

        private void AssertBars(int soulHealth, int bodyHealth, int mindHealth)
        {
            Enemy enemy = battle.Enemies[0];
            Assert.AreEqual(soulHealth, enemy.GetHealth(CharacterType.Soul).Current, "Soul");
            Assert.AreEqual(bodyHealth, enemy.GetHealth(CharacterType.Body).Current, "Body");
            Assert.AreEqual(mindHealth, enemy.GetHealth(CharacterType.Mind).Current, "Mind");
        }

        private static IEffectDefinition Damage()
        {
            return new FakeEffectDefinition(EffectKind.Damage, 10, null, EffectTrigger.EachTurn);
        }

        private void PlaceAttack(string id, CharacterType owner)
        {
            Place(
                Create(id, owner, CardCategory.Attack, (PropertyKey.AttacksPerTurn, 1), Damage()),
                SlotType.Attack);
        }

        private void PlaceNazarAttack(int charges)
        {
            IEffectDefinition addNazar = new FakeEffectDefinition(
                EffectKind.AddNazar, charges, null, EffectTrigger.EachTurn);
            Place(
                Create(
                    "nazar", CharacterType.Mind, CardCategory.Attack,
                    (PropertyKey.AttacksPerTurn, 1), Damage(), addNazar),
                SlotType.Attack);
        }

        private void PlaceGambit(params IEffectDefinition[] otherEffects)
        {
            IEffectDefinition carrier = new FakeEffectDefinition(EffectKind.AimCarrier, 0);
            IEffectDefinition[] effects = otherEffects.Append(carrier).ToArray();
            Place(
                Create("gambit", CharacterType.Mind, CardCategory.Attack, (PropertyKey.AttacksPerTurn, 0), effects),
                SlotType.Attack);
        }

        private CardInstance CreateAim(EffectKind aim, int turns = 3)
        {
            return CreateFunctional("aim", turns, new FakeEffectDefinition(aim, 0));
        }

        private CardInstance CreateFunctional(string id, int turns, IEffectDefinition effect)
        {
            return Create(
                id, CharacterType.Mind, CardCategory.Functional, (PropertyKey.DurationTurns, turns), effect);
        }

        private CardInstance Create(
            string id,
            CharacterType owner,
            CardCategory category,
            (PropertyKey, int) property,
            params IEffectDefinition[] effects)
        {
            var properties = new CardProperties(new[] { property });
            return factory.Create(
                new FakeCardDefinition(id, category, properties, effects, owner),
                battle.Characters.First(character => character.Type == owner));
        }

        private CardSlot PlaceFunctional(CardInstance card)
        {
            CardSlot slot = Place(card, SlotType.Functional);
            ((FunctionalCard)card).BeginActivation();
            return slot;
        }

        private CardSlot Place(CardInstance card, SlotType type)
        {
            CardSlot slot = battle.Slots.Slots.First(item => item.Type == type && item.IsEmpty);
            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
            return slot;
        }

        private CardSlot FunctionalSlot(int index)
        {
            return battle.Slots.Slots.Where(slot => slot.Type == SlotType.Functional).ElementAt(index);
        }
    }
}