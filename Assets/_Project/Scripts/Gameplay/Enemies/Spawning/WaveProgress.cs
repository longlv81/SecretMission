using System;

namespace SecretMission.Gameplay.Enemies.Spawning
{
    /// <summary>
    /// Đếm tiến trình các đợt địch của <see cref="EnemySpawner"/> (thuần C# — test EditMode). Một đợt xong khi đã sinh
    /// hết số địch dự kiến (sinh lỗi cũng tính là xong lượt) <b>và</b> không còn con nào sống.
    /// </summary>
    public sealed class WaveProgress
    {
        private readonly int[] _waveSizes;

        public WaveProgress(int[] waveSizes)
        {
            _waveSizes = waveSizes ?? throw new ArgumentNullException(nameof(waveSizes));
            for (int i = 0; i < _waveSizes.Length; i++)
            {
                if (_waveSizes[i] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(waveSizes), "Số địch mỗi đợt không được âm.");
                }
            }
        }

        public int WaveCount => _waveSizes.Length;

        /// <summary>Chỉ số đợt đang chạy; -1 khi chưa bắt đầu.</summary>
        public int CurrentWave { get; private set; } = -1;

        /// <summary>Số địch của đợt hiện tại còn chờ sinh.</summary>
        public int PendingSpawns { get; private set; }

        /// <summary>Số địch đang sống (đã sinh, chưa chết).</summary>
        public int Alive { get; private set; }

        public int TotalKilled { get; private set; }

        public bool HasStarted => CurrentWave >= 0;

        public bool IsWaveCleared => HasStarted && PendingSpawns == 0 && Alive == 0;

        public bool HasNextWave => CurrentWave + 1 < _waveSizes.Length;

        /// <summary>Đợt cuối đã xong. Không có đợt nào thì luôn coi là xong.</summary>
        public bool IsAllCleared => _waveSizes.Length == 0 || (IsWaveCleared && !HasNextWave);

        /// <summary>Sang đợt kế. Trả false nếu đã hết đợt.</summary>
        public bool StartNextWave()
        {
            if (!HasNextWave)
            {
                return false;
            }
            CurrentWave++;
            PendingSpawns = _waveSizes[CurrentWave];
            return true;
        }

        public void NotifySpawned()
        {
            ConsumePending();
            Alive++;
        }

        /// <summary>Không sinh được (thiếu prefab...) — bỏ lượt đó để đợt vẫn kết thúc được.</summary>
        public void NotifySpawnFailed() => ConsumePending();

        public void NotifyKilled()
        {
            if (Alive <= 0)
            {
                throw new InvalidOperationException("Không còn địch nào sống để báo chết.");
            }
            Alive--;
            TotalKilled++;
        }

        private void ConsumePending()
        {
            if (PendingSpawns <= 0)
            {
                throw new InvalidOperationException("Đợt hiện tại không còn lượt sinh nào.");
            }
            PendingSpawns--;
        }
    }
}
