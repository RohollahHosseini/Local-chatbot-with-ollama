namespace LocalChatbot.Api.Infrastructure.Storage
{
    public interface IFileStorage
    {
        Task<string> SaveAsync(
    Stream content,
    string fileName,
    CancellationToken cancellationToken = default);

        Task<Stream?> GetAsync(
            string storagePath,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            string storagePath,
            CancellationToken cancellationToken = default);
    }
}
