namespace HackedDesign
{
    /// <summary>Something Lockout can shut for a while, such as a door.</summary>
    public interface ILockable
    {
        bool IsLocked { get; }

        /// <summary>Returns false if the lock had no effect.</summary>
        bool Lock(float duration);
    }
}
