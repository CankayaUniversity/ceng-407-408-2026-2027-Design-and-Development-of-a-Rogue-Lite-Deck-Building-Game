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
    public class MindGuardTests
    {
        private Character soul;
        private Character body;
        private Character mind;
        private CardFactory factory;
        private BattleSystem battle;
        private List<string> log;

        [SetUp]
        public void SetUp()
        {
            soul = new Character(CharacterType.Soul, 100);
            body = new Character(CharacterType.Body, 100);
            mind = new Character(CharacterType.Mind, 100);
            factory = new CardFactory();
        }

        [TestCase(EffectKind.GuardSoul, CharacterType.Soul)]
        [TestCase(EffectKind.GuardBody, CharacterType.Body)]
        public void ResolveTurn_GuardWithMindGuard_MindTakesHalf(EffectKind guard, CharacterType target)
        {
            StartBattle(Hit(target, 30));
            PlaceMindGuard(50);
            PlaceGuard(guard);

            battle.ResolveTurn();

            AssertHealth(100, 100, 85);
        }

        [TestCase(EffectKind.GuardSoul, CharacterType.Soul, 70, 100)]
        [TestCase(EffectKind.GuardBody, CharacterType.Body, 100, 70)]
        public void ResolveTurn_GuardWithoutMindGuard_ChangesNothing(
            EffectKind guard, CharacterType target, int soulHealth, int bodyHealth)
        {
            StartBattle(Hit(target, 30));
            PlaceGuard(guard);

            battle.ResolveTurn();

            AssertHealth(soulHealth, bodyHealth, 100);
        }

        [TestCase(CharacterType.Soul, 70, 100, 100)]
        [TestCase(CharacterType.Body, 100, 70, 100)]
        [TestCase(CharacterType.Mind, 100, 100, 70)]
        public void ResolveTurn_MindGuardAlone_ChangesNothing(
            CharacterType target, int soulHealth, int bodyHealth, int mindHealth)
        {
            StartBattle(Hit(target, 30));
            PlaceMindGuard(50);

            battle.ResolveTurn();

            AssertHealth(soulHealth, bodyHealth, mindHealth);
        }

        [TestCase(EffectKind.GuardSoul, CharacterType.Body, 100, 70)]
        [TestCase(EffectKind.GuardBody, CharacterType.Soul, 70, 100)]
        public void ResolveTurn_GuardOfOtherCharacter_ChangesNothing(
            EffectKind guard, CharacterType target, int soulHealth, int bodyHealth)
        {
            StartBattle(Hit(target, 30));
            PlaceMindGuard(50);
            PlaceGuard(guard);

            battle.ResolveTurn();

            AssertHealth(soulHealth, bodyHealth, 100);
            CollectionAssert.IsEmpty(log);
        }

        [Test]
        public void ResolveTurn_BothGuards_MindTakesHalfOfEveryHit()
        {
            StartBattle(
                Hit(CharacterType.Soul, 30), Hit(CharacterType.Body, 20), Hit(CharacterType.Mind, 10));
            PlaceMindGuard(50);
            PlaceGuard(EffectKind.GuardSoul);
            PlaceGuard(EffectKind.GuardBody);

            battle.ResolveTurn();

            AssertHealth(100, 100, 70);
        }

        [TestCase(EffectKind.GuardSoul)]
        [TestCase(EffectKind.GuardBody)]
        public void ResolveTurn_HitAlreadyForMind_MindTakesHalf(EffectKind guard)
        {
            StartBattle(Hit(CharacterType.Mind, 30));
            PlaceMindGuard(50);
            PlaceGuard(guard);

            battle.ResolveTurn();

            AssertHealth(100, 100, 85);
        }

        [TestCase(15, 50, 92)]
        [TestCase(14, 50, 93)]
        [TestCase(10, 25, 97)]
        [TestCase(9, 25, 98)]
        public void ResolveTurn_PercentOfDamage_RoundsHalfUp(int damage, int percent, int mindHealth)
        {
            StartBattle(Hit(CharacterType.Body, damage));
            PlaceMindGuard(percent);
            PlaceGuard(EffectKind.GuardBody);

            battle.ResolveTurn();

            AssertHealth(100, 100, mindHealth);
        }

        [Test]
        public void ResolveTurn_ArmorOfProtectedCharacter_DoesNotCount()
        {
            StartBattle(Hit(CharacterType.Body, 30));
            PlaceMindGuard(50);
            PlaceArmor(body, 100, CharacterType.Body);
            PlaceArmor(body, 100, CharacterType.Mind);
            PlaceGuard(EffectKind.GuardBody);

            battle.ResolveTurn();

            AssertHealth(100, 100, 85);
        }

        [Test]
        public void ResolveTurn_ArmorOfMind_CountsForRedirectedHit()
        {
            // 30 becomes 15 for Mind, and 50 armor makes it 10.
            StartBattle(Hit(CharacterType.Body, 30));
            PlaceMindGuard(50);
            PlaceArmor(mind, 50, CharacterType.Mind);
            PlaceGuard(EffectKind.GuardBody);

            battle.ResolveTurn();

            AssertHealth(100, 100, 90);
        }

        [Test]
        public void ResolveTurn_GuardIsOver_BodyIsHitAgain()
        {
            StartBattle(Hit(CharacterType.Body, 30));
            PlaceMindGuard(50);
            PlaceGuard(EffectKind.GuardBody, 1);

            battle.ResolveTurn();
            battle.ResolveTurn();

            AssertHealth(100, 70, 85);
        }

        [Test]
        public void ResolveTurn_RedirectedHit_TriggersGuardsBeforeArmor()
        {
            StartBattle(Hit(CharacterType.Body, 30));
            PlaceMindGuard(50);
            PlaceArmor(mind, 50, CharacterType.Mind);
            PlaceGuard(EffectKind.GuardBody);

            battle.ResolveTurn();

            CollectionAssert.AreEqual(
                new[] { "mind_guard triggered 0", "guard triggered 1", "armor triggered 2" }, log);
        }

        // Helpers

        // One enemy for every action. All of them act in every turn.
        private void StartBattle(params EnemyAction[] actions)
        {
            IEnemyDefinition[] enemies = actions
                .Select(action => (IEnemyDefinition)new FakeEnemyDefinition("enemy_test", 100, action))
                .ToArray();
            battle = new BattleSystem(new BattleSetup(
                new[] { soul, body, mind },
                new FakeEncounterDefinition("encounter_test", enemies),
                new SeededRandom(1), 3, 3, 3, 3, 3, 5,
                new CardInstance[0], new FunctionalCard[0]));
            battle.Start();

            log = new List<string>();
            battle.Events.CardTriggered += (card, order) => log.Add($"{card.Definition.Id} triggered {order}");
            battle.Events.CardTriggerFailed += (card, order) => log.Add($"{card.Definition.Id} failed {order}");
        }

        private static EnemyAction Hit(CharacterType target, int amount)
        {
            var damage = new FakeEffectDefinition(
                EffectKind.Damage, amount, new CharacterDamageType(target), EffectTrigger.EachTurn);
            return new EnemyAction(new IEffectDefinition[] { damage }, 1, target);
        }

        private void AssertHealth(int soulHealth, int bodyHealth, int mindHealth)
        {
            Assert.AreEqual(soulHealth, soul.Health.Current, "Soul");
            Assert.AreEqual(bodyHealth, body.Health.Current, "Body");
            Assert.AreEqual(mindHealth, mind.Health.Current, "Mind");
        }

        private void PlaceMindGuard(int percent)
        {
            Place("mind_guard", mind, CardCategory.Defense, SlotType.Defense,
                new FakeEffectDefinition(EffectKind.MindGuard, percent), 1);
        }

        private void PlaceArmor(Character owner, int armor, CharacterType damageType)
        {
            Place("armor", owner, CardCategory.Defense, SlotType.Defense,
                new FakeEffectDefinition(EffectKind.Armor, armor, new CharacterDamageType(damageType)), 1);
        }

        private void PlaceGuard(EffectKind kind, int turns = 3)
        {
            CardInstance card = Place("guard", mind, CardCategory.Functional, SlotType.Functional,
                new FakeEffectDefinition(kind, 0), turns);
            ((FunctionalCard)card).BeginActivation();
        }

        private CardInstance Place(
            string id, Character owner, CardCategory category, SlotType slotType, IEffectDefinition effect, int turns)
        {
            var properties = new CardProperties(new[] { (PropertyKey.DurationTurns, turns) });
            CardInstance card = factory.Create(
                new FakeCardDefinition(id, category, properties, new[] { effect }, owner.Type), owner);
            CardSlot slot = battle.Slots.Slots.First(item => item.Type == slotType && item.IsEmpty);

            Assert.IsTrue(battle.Slots.TryPlace(card, slot));
            return card;
        }
    }
}