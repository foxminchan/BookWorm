namespace BookWorm.SharedKernel.SeedWork;

public interface ISoftDelete
{
    bool IsDeleted { get; set; }

    /// <summary>
    ///     Marks the entity as deleted.
    /// </summary>
    void Delete();
}
