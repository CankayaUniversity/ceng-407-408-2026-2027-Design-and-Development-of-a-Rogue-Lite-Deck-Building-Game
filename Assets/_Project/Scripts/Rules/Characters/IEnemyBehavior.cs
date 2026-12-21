using Corpanimente.Rules.Battle;
using Corpanimente.Rules.Core;

namespace Corpanimente.Rules.Characters
{
    /// <summary>Decides what an enemy does next. Returns null if the enemy never acts.</summary>
    public interface IEnemyBehavior
    {
        EnemyAction ChooseAction(BattleSystem battle, IRandom random);
    }
}