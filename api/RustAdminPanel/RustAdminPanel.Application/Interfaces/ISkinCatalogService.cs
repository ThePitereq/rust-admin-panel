namespace RustAdminPanel.Application.Interfaces;

public interface ISkinCatalogService
{
    void Refresh(IReadOnlyCollection<long> skinIds);
}
