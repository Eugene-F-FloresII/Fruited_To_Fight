using System;
using Controllers;
using Data;

namespace Shared.Events
{
    public static class Events_Boss
    {
        public static Action<EnemyController, EnemyBossConfig> OnBossSpawned { get; set; }
        public static Action<EnemyController, EnemyBossConfig> OnBossEnragedEvent { get; set; }
        public static Action<EnemyController, EnemyBossConfig> OnBossDiedEvent { get; set; }
    }
}
