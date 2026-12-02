using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace ECommerce_Application.Common.Interfaces
{
    public sealed record ImageStoredResult(
        string Url,            // URL public cho FE dung
        string Path,           // Duong dan tuong doi trong storage
        string ContentType,
        long SizeBytes
    );

    public interface IImageStorage
    {
        // Luu 1 anh, folder vi du: "products/123" hoac "tmp"
        Task<ImageStoredResult> SaveAsync(IFormFile file, string folder, CancellationToken ct = default);

        // Xoa theo path hoac URL
        Task DeleteAsync(string path, CancellationToken ct = default);

        // Tao URL public tu relative path
        string GetPublicUrl(string path);

        // Di chuyen anh giua cac folder (vi du: tmp -> products/123)
        Task<ImageStoredResult> MoveAsync(string path, string toFolder, CancellationToken ct = default);

        // Boc tach relative path chuan tu URL hoac path bat ky
        string ExtractRelativePath(string urlOrPath);
    }
}