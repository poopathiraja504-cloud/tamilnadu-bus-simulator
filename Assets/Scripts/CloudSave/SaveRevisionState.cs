using System;

namespace TamilNaduBusSimulator.CloudSave
{
    [Serializable]
    public sealed class SaveRevisionState
    {
        public int ProfileRevision { get; private set; }
        public int SaveRevision { get; private set; }
        public bool IsInitialized { get; private set; }

        public void Set(int profileRevision, int saveRevision)
        {
            if (profileRevision < 0)
                throw new ArgumentOutOfRangeException(nameof(profileRevision));
            if (saveRevision < 0)
                throw new ArgumentOutOfRangeException(nameof(saveRevision));
            if (IsInitialized && profileRevision < ProfileRevision)
                throw new ArgumentOutOfRangeException(
                    nameof(profileRevision), "A cloud profile revision cannot move backwards.");
            if (IsInitialized && saveRevision < SaveRevision)
                throw new ArgumentOutOfRangeException(
                    nameof(saveRevision), "A cloud save revision cannot move backwards.");

            ProfileRevision = profileRevision;
            SaveRevision = saveRevision;
            IsInitialized = true;
        }

        public void SetSaveRevision(int saveRevision)
        {
            if (!IsInitialized)
                throw new InvalidOperationException("Load cloud state before updating its revision.");
            if (saveRevision < SaveRevision)
                throw new ArgumentOutOfRangeException(
                    nameof(saveRevision), "A cloud save revision cannot move backwards.");

            SaveRevision = saveRevision;
        }

        public void Reset()
        {
            ProfileRevision = 0;
            SaveRevision = 0;
            IsInitialized = false;
        }
    }
}
