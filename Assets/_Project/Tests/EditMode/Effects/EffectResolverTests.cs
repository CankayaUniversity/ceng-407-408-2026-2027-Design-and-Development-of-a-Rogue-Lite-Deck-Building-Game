using System;
using Corpanimente.Rules.Cards;
using Corpanimente.Rules.Characters;
using Corpanimente.Rules.Effects;
using Corpanimente.Tests.Fakes;
using NUnit.Framework;

namespace Corpanimente.Tests.Effects
{
    public class EffectResolverTests
    {
        private sealed class FakeTargetSelector : ITargetSelector
        {
            private readonly Health target;

            public int CallCount { get; private set; }

            public FakeTargetSelector(Health target)
            {
                this.target = target;
            }

            public Health SelectTarget(
                IEffectDefinition effect, EffectContext context)
            {
                CallCount++;
                return target;
            }
        }

        private sealed class RecordingDamageHandler : IEffectHandler
        {
            public EffectKind Kind => EffectKind.Damage;
            public bool NeedsTarget => true;

            public IEffectDefinition ReceivedEffect { get; private set; }
            public EffectContext ReceivedContext { get; private set; }

            public bool Apply(
                IEffectDefinition effect, EffectContext context)
            {
                ReceivedEffect = effect;
                ReceivedContext = context;
                return false;
            }
        }

        // Changes nothing, so only its own answer can decide the result of Resolve.
        private sealed class FixedAnswerHandler : IEffectHandler
        {
            private readonly bool answer;

            public EffectKind Kind => EffectKind.Upgrade;
            public bool NeedsTarget { get; }

            public EffectContext ReceivedContext { get; private set; }

            public FixedAnswerHandler(bool needsTarget, bool answer)
            {
                NeedsTarget = needsTarget;
                this.answer = answer;
            }

            public bool Apply(
                IEffectDefinition effect, EffectContext context)
            {
                ReceivedContext = context;
                return answer;
            }
        }

        private static EffectContext CreateContext(Health target = null)
        {
            return new EffectContext(null, null, null, null, target, 0);
        }

        private static EffectResolver CreateResolver(ITargetSelector selector)
        {
            return new EffectResolver(
                new IEffectHandler[]
                {
                    new DamageHandler(),
                    new HealHandler()
                },
                selector);
        }

        [TestCase(3, 7)]
        [TestCase(6, 4)]
        [TestCase(20, 0)]
        public void Resolve_Damage_ReducesTargetHealth(
            int amount, int expectedHealth)
        {
            var health = new Health(10);
            var selector = new FakeTargetSelector(health);
            var resolver = CreateResolver(selector);
            var effect = new FakeEffectDefinition(
                EffectKind.Damage, amount,
                new FakeDamageType("damage_test"));

            resolver.Resolve(effect, CreateContext());

            Assert.AreEqual(expectedHealth, health.Current);
            Assert.AreEqual(1, selector.CallCount);
        }

        [TestCase(3, 8)]
        [TestCase(20, 10)]
        public void Resolve_Heal_RestoresLivingTarget(
            int amount, int expectedHealth)
        {
            var health = new Health(10);
            health.TakeDamage(5);

            var resolver = CreateResolver(
                new FakeTargetSelector(health));

            var effect = new FakeEffectDefinition(
                EffectKind.Heal, amount);

            resolver.Resolve(effect, CreateContext());

            Assert.AreEqual(expectedHealth, health.Current);
            Assert.IsTrue(health.IsAlive);
        }

        [Test]
        public void Resolve_Heal_DoesNotReviveDeadTarget()
        {
            var health = new Health(10);
            health.TakeDamage(10);

            var resolver = CreateResolver(
                new FakeTargetSelector(health));

            var effect = new FakeEffectDefinition(
                EffectKind.Heal, 5);

            resolver.Resolve(effect, CreateContext());

            Assert.AreEqual(0, health.Current);
            Assert.IsFalse(health.IsAlive);
        }

        [Test]
        public void Resolve_UnregisteredKind_ThrowsClearError()
        {
            var resolver = CreateResolver(
                new FakeTargetSelector(new Health(10)));

            var effect = new FakeEffectDefinition(
                EffectKind.Upgrade, 3);

            var exception = Assert.Throws<InvalidOperationException>(
                () => resolver.Resolve(effect, CreateContext()));

            StringAssert.Contains("Upgrade", exception.Message);
            StringAssert.Contains("No handler", exception.Message);
        }

        [Test]
        public void Constructor_DuplicateKind_ThrowsClearError()
        {
            var selector = new FakeTargetSelector(new Health(10));

            var exception = Assert.Throws<ArgumentException>(
                () => new EffectResolver(
                    new IEffectHandler[]
                    {
                        new DamageHandler(),
                        new DamageHandler()
                    },
                    selector));

            StringAssert.Contains("Damage", exception.Message);
            StringAssert.Contains("already registered", exception.Message);
        }

        [Test]
        public void Resolve_UsesSelectorTargetInsteadOfContextTarget()
        {
            var originalTarget = new Health(10);
            var selectedTarget = new Health(10);
            var selector = new FakeTargetSelector(selectedTarget);
            var resolver = CreateResolver(selector);

            var effect = new FakeEffectDefinition(
                EffectKind.Damage, 4,
                new FakeDamageType("damage_test"));

            resolver.Resolve(effect, CreateContext(originalTarget));

            Assert.AreEqual(10, originalTarget.Current);
            Assert.AreEqual(6, selectedTarget.Current);
            Assert.AreEqual(1, selector.CallCount);
        }

        [Test]
        public void Resolve_DamageType_ReachesHandlerUnchanged()
        {
            var damageType = new FakeDamageType("damage_test");
            var effect = new FakeEffectDefinition(
                EffectKind.Damage, 3, damageType);

            var health = new Health(10);
            var handler = new RecordingDamageHandler();

            var resolver = new EffectResolver(
                new IEffectHandler[] { handler },
                new FakeTargetSelector(health));

            resolver.Resolve(effect, CreateContext());

            Assert.AreSame(effect, handler.ReceivedEffect);
            Assert.AreSame(damageType, handler.ReceivedEffect.DamageType);
            Assert.AreSame(health, handler.ReceivedContext.Target);
        }

        [Test]
        public void Resolve_PreservesActivationId()
        {
            var handler = new RecordingDamageHandler();

            var resolver = new EffectResolver(
                new IEffectHandler[] { handler },
                new FakeTargetSelector(new Health(10)));

            var context = new EffectContext(
                null, null, null, null, null, 7);

            var effect = new FakeEffectDefinition(
                EffectKind.Damage, 3,
                new FakeDamageType("damage_test"));

            resolver.Resolve(effect, context);

            Assert.AreEqual(7, handler.ReceivedContext.ActivationId);
        }

        [Test]
        public void Resolve_PreservesEnemy()
        {
            var enemy = new Enemy(new FakeEnemyDefinition("enemy_test", 20));
            var handler = new RecordingDamageHandler();

            var resolver = new EffectResolver(
                new IEffectHandler[] { handler },
                new FakeTargetSelector(new Health(10)));

            var context = new EffectContext(
                null, null, null, enemy, null, 0);

            var effect = new FakeEffectDefinition(
                EffectKind.Damage, 3,
                new FakeDamageType("damage_test"));

            resolver.Resolve(effect, context);

            Assert.AreSame(enemy, handler.ReceivedContext.Enemy);
        }

        [Test]
        public void Resolve_NullSelectedTarget_SkipsEffect()
        {
            var handler = new RecordingDamageHandler();

            var resolver = new EffectResolver(
                new IEffectHandler[] { handler },
                new FakeTargetSelector(null));

            var effect = new FakeEffectDefinition(
                EffectKind.Damage, 3,
                new FakeDamageType("damage_test"));

            resolver.Resolve(effect, CreateContext());

            Assert.IsNull(handler.ReceivedEffect);
        }

        // Handlers without a target

        [Test]
        public void Resolve_HandlerWithoutTarget_RunsWithEmptyTarget()
        {
            var selector = new FakeTargetSelector(new Health(10));
            var handler = new FixedAnswerHandler(needsTarget: false, answer: true);

            var resolver = new EffectResolver(
                new IEffectHandler[] { handler }, selector);

            // The context has a target, so passing it on by mistake is noticed.
            resolver.Resolve(
                new FakeEffectDefinition(EffectKind.Upgrade, 1),
                CreateContext(new Health(10)));

            Assert.AreEqual(0, selector.CallCount);
            Assert.IsNotNull(handler.ReceivedContext);
            Assert.IsNull(handler.ReceivedContext.Target);
        }

        // The returned value

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void Resolve_AnyHandler_ReturnsItsAnswer(
            bool needsTarget, bool answer)
        {
            var resolver = new EffectResolver(
                new IEffectHandler[] { new FixedAnswerHandler(needsTarget, answer) },
                new FakeTargetSelector(new Health(10)));

            bool result = resolver.Resolve(
                new FakeEffectDefinition(EffectKind.Upgrade, 1), CreateContext());

            Assert.AreEqual(answer, result);
        }

        [Test]
        public void Resolve_NullSelectedTarget_ReturnsFalse()
        {
            var resolver = new EffectResolver(
                new IEffectHandler[] { new FixedAnswerHandler(needsTarget: true, answer: true) },
                new FakeTargetSelector(null));

            bool result = resolver.Resolve(
                new FakeEffectDefinition(EffectKind.Upgrade, 1), CreateContext());

            Assert.IsFalse(result);
        }

        [TestCase(3, true)]
        [TestCase(0, false)]
        public void Resolve_Damage_ReturnsWhetherHealthChanged(
            int amount, bool expected)
        {
            var resolver = CreateResolver(
                new FakeTargetSelector(new Health(10)));

            var effect = new FakeEffectDefinition(
                EffectKind.Damage, amount,
                new FakeDamageType("damage_test"));

            Assert.AreEqual(expected, resolver.Resolve(effect, CreateContext()));
        }

        [TestCase(5, true)]
        [TestCase(0, false)]
        public void Resolve_Heal_ReturnsWhetherHealthChanged(
            int missingHealth, bool expected)
        {
            var health = new Health(10);
            health.TakeDamage(missingHealth);

            var resolver = CreateResolver(
                new FakeTargetSelector(health));

            var effect = new FakeEffectDefinition(
                EffectKind.Heal, 3);

            Assert.AreEqual(expected, resolver.Resolve(effect, CreateContext()));
        }
    }
}