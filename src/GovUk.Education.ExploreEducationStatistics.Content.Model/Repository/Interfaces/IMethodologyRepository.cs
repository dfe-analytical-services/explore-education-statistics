#nullable enable
namespace GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;

public interface IMethodologyRepository
{
    Task<List<Methodology>> GetByPublication(Guid publicationId);

    Task<Publication> GetOwningPublication(Guid methodologyId);

    Task<List<Guid>> GetAllPublicationIds(Guid methodologyId);

    /// <summary>
    /// Published methodologies not linked to the publication, whose owning publication belongs to the tenant.
    /// </summary>
    Task<List<Methodology>> GetPublishedMethodologiesUnrelatedToPublication(Guid publicationId, string tenant);
}
