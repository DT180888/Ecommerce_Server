using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ECommerce_API.Common.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace ECommerce_API.Infrastructure.Services.ImageStorage
{
    /// <summary>
    /// Triển khai dịch vụ lưu trữ ảnh cục bộ trên Server (Local Storage).
    /// Tích hợp kỹ thuật Content-Based Deduplication (Dấu vân tay số SHA-256)
    /// giúp nhận diện ảnh trùng lặp, chống tốn dung lượng đĩa và tăng tốc độ xử lý.
    /// </summary>
    [RegisterSingleton]
    public sealed class LocalImageStorage : IImageStorage
    {
        private readonly ImageStorageOptions _opt;

        public LocalImageStorage(IOptions<ImageStorageOptions> opt)
        {
            _opt = opt.Value;
            Directory.CreateDirectory(_opt.RootPath);
            Directory.CreateDirectory(Path.Combine(_opt.RootPath, "tmp"));
            Directory.CreateDirectory(Path.Combine(_opt.RootPath, "products"));
            Directory.CreateDirectory(Path.Combine(_opt.RootPath, "categories"));
            Directory.CreateDirectory(Path.Combine(_opt.RootPath, "collections"));
            Directory.CreateDirectory(Path.Combine(_opt.RootPath, "banners"));
        }

        /// <summary>
        /// Lưu file ảnh với kỹ thuật Deduplication (Chống trùng lặp nội dung):
        /// - Bước 1: Validate dung lượng và định dạng cho phép.
        /// - Bước 2: Kiểm tra Magic Bytes nhị phân (chống giả mạo đuôi file).
        /// - Bước 3: Tính toán mã băm SHA-256 từ nội dung byte (Dấu vân tay số bất biến).
        /// - Bước 4: Kiểm tra xem ảnh này đã từng tồn tại trên server chưa (kể cả upload hôm nay hay hôm qua).
        ///   + NẾU ĐÃ CÓ: Bỏ qua ghi đĩa, trả về ngay URL của ảnh hiện hữu (Tốc độ ~0ms).
        ///   + NẾU CHƯA CÓ: Ghi file mới ra đĩa qua FileStream (Zero-LOH RAM).
        /// </summary>
        public async Task<ImageStoredResult> SaveAsync(IFormFile file, string folder, CancellationToken ct = default)
        {
            // ── BƯỚC 1: VALIDATE KÍCH THƯỚC VÀ MIME-TYPE CƠ BẢN ──
            if (file.Length == 0) throw new InvalidOperationException("File rỗng.");
            if (file.Length > _opt.MaxFileSizeBytes)
                throw new InvalidOperationException($"File vượt quá giới hạn cho phép: {_opt.MaxFileSizeBytes} bytes.");

            var contentType = file.ContentType?.ToLowerInvariant() ?? "";
            if (!_opt.AllowedMimeTypes.Contains(contentType))
                throw new InvalidOperationException($"Định dạng không được hỗ trợ: {contentType}");

            // ── BƯỚC 2: KIỂM TRA MAGIC BYTES (CHỮ KÝ FILE THẬT SỰ) ──
            await using var stream = file.OpenReadStream();
            var header = new byte[16];
            await stream.ReadAsync(header.AsMemory(0, Math.Min((int)file.Length, 16)), ct);
            ValidateMagicBytes(header, contentType);

            // ── BƯỚC 3: TÍNH TOÁN DẤU VÂN TAY SỐ (CONTENT HASH SHA-256) ──
            stream.Position = 0; // Đưa con trỏ stream về đầu để tính toàn bộ file
            using var sha256 = SHA256.Create();
            var hashBytes = await sha256.ComputeHashAsync(stream, ct);
            var fileHash = Convert.ToHexString(hashBytes).ToLowerInvariant(); // Mã băm 64 ký tự hex

            var ext = GetExtensionByContentType(contentType); // .jpg / .png / .webp / .gif
            var fileName = $"{fileHash}{ext}";

            // ── BƯỚC 4: KỸ THUẬT DEDUPLICATION (KIỂM TRA TRÙNG LẶP NỘI DUNG) ──
            // 4.1. Kiểm tra xem file mang mã băm này đã tồn tại ở bất kỳ thư mục nào trên server chưa
            var existingFile = Directory.EnumerateFiles(_opt.RootPath, $"{fileHash}.*", SearchOption.AllDirectories)
                .FirstOrDefault();

            if (existingFile != null)
            {
                // PHÁT HIỆN ẢNH ĐÃ TỒN TẠI TỪ TRƯỚC (Hôm nay hay hôm qua đều nhận ra)
                // -> Không tốn công ghi đĩa, trả về ngay URL sẵn có để tái sử dụng
                var relExisting = Path.GetRelativePath(_opt.RootPath, existingFile).Replace('\\', '/');
                var existingUrl = $"{_opt.BaseUrl.TrimEnd('/')}/{relExisting}".Replace('\\', '/');
                var existingInfo = new FileInfo(existingFile);
                return new ImageStoredResult(existingUrl, relExisting, contentType, existingInfo.Length);
            }

            // 4.2. Nếu là ảnh MỚI HOÀN TOÀN: Ghi vào thư mục đích (thường là "tmp")
            var safeFolder = SanitizeFolder(folder);
            var dir = Path.Combine(_opt.RootPath, safeFolder);
            Directory.CreateDirectory(dir);

            var savePath = Path.Combine(dir, fileName);

            if (!File.Exists(savePath))
            {
                stream.Position = 0; // Đặt lại con trỏ stream để ghi đĩa
                await using var fileStream = new FileStream(savePath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                await stream.CopyToAsync(fileStream, ct);
            }

            var relPath = $"{safeFolder}/{fileName}".Replace('\\', '/');
            var url = $"{_opt.BaseUrl.TrimEnd('/')}/{relPath}".Replace('\\', '/');

            return new ImageStoredResult(url, relPath, contentType, file.Length);
        }

        /// <summary>
        /// Xóa file vật lý trên đĩa cứng an toàn.
        /// </summary>
        public Task DeleteAsync(string path, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(path)) return Task.CompletedTask;
            var safeRelPath = ExtractRelativePath(path);
            if (string.IsNullOrWhiteSpace(safeRelPath)) return Task.CompletedTask;

            var physical = Path.Combine(_opt.RootPath, safeRelPath);
            if (File.Exists(physical))
            {
                try
                {
                    File.Delete(physical);
                }
                catch
                {
                    // Nuốt lỗi nếu file đang bị khóa hoặc đã được dọn dẹp trước đó
                }
            }
            return Task.CompletedTask;
        }

        public string GetPublicUrl(string path)
        {
            var relPath = ExtractRelativePath(path);
            return $"{_opt.BaseUrl.TrimEnd('/')}/{relPath}".Replace('\\', '/');
        }

        /// <summary>
        /// Di chuyển ảnh từ thư mục tạm sang thư mục vĩnh viễn (Two-Phase Move).
        /// Nếu tại thư mục đích đã tồn tại cùng file ảnh (cùng tên Hash) -> Tái sử dụng và dọn file ở tmp.
        /// </summary>
        public Task<ImageStoredResult> MoveAsync(string path, string toFolder, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Đường dẫn nguồn không được rỗng.", nameof(path));

            var safeRelPath = ExtractRelativePath(path);
            var src = Path.Combine(_opt.RootPath, safeRelPath);
            if (!File.Exists(src))
                throw new FileNotFoundException("Không tìm thấy file nguồn.", src);

            var safeFolder = SanitizeFolder(toFolder);
            var dir = Path.Combine(_opt.RootPath, safeFolder);
            Directory.CreateDirectory(dir);

            var fileName = Path.GetFileName(src);
            var dst = Path.Combine(dir, fileName);

            // NẾU TẠI THƯ MỤC ĐÍCH ĐÃ CÓ ẢNH NÀY (Trùng mã Hash)
            if (File.Exists(dst))
            {
                // Nếu file nguồn khác file đích -> Xóa file tạm để giải phóng rác
                if (!string.Equals(src, dst, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(src); } catch { }
                }
            }
            else
            {
                // Chuyển file vật lý sang thư mục chính thức
                File.Move(src, dst);
            }

            var relPath = $"{safeFolder}/{Path.GetFileName(dst)}".Replace('\\', '/');
            var url = $"{_opt.BaseUrl.TrimEnd('/')}/{relPath}".Replace('\\', '/');
            var contentType = GetContentTypeFromExt(Path.GetExtension(dst).ToLowerInvariant());
            var info = new FileInfo(dst);

            return Task.FromResult(new ImageStoredResult(url, relPath, contentType, info.Length));
        }

        /// <summary>
        /// Bóc tách Relative Path chuẩn hóa từ bất kỳ định dạng URL/Path nào
        /// (Hỗ trợ URL tuyệt đối domain, tiền tố /uploads/, dấu gạch chéo ngược Windows \...).
        /// </summary>
        public string ExtractRelativePath(string urlOrPath)
        {
            if (string.IsNullOrWhiteSpace(urlOrPath))
                return string.Empty;

            var cleaned = urlOrPath.Trim().Replace('\\', '/');

            var baseMarker = _opt.BaseUrl.TrimEnd('/') + "/";
            var baseIdx = cleaned.IndexOf(baseMarker, StringComparison.OrdinalIgnoreCase);
            if (baseIdx >= 0)
            {
                return cleaned[(baseIdx + baseMarker.Length)..].TrimStart('/');
            }

            const string uploadsMarker = "/uploads/";
            var uploadsIdx = cleaned.IndexOf(uploadsMarker, StringComparison.OrdinalIgnoreCase);
            if (uploadsIdx >= 0)
            {
                return cleaned[(uploadsIdx + uploadsMarker.Length)..].TrimStart('/');
            }

            if (cleaned.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
            {
                return cleaned["uploads/".Length..].TrimStart('/');
            }

            return cleaned.TrimStart('/');
        }

        private static string SanitizeFolder(string folder)
        {
            folder = folder.Replace('\\', '/').Trim().Trim('/');
            folder = Regex.Replace(folder.ToLowerInvariant(), @"[^a-z0-9/_\-]", "");
            return folder;
        }

        private static string GetExtensionByContentType(string contentType)
            => contentType switch
            {
                "image/jpeg" => ".jpg",
                "image/png" => ".png",
                "image/webp" => ".webp",
                "image/gif" => ".gif",
                _ => ".bin"
            };

        /// <summary>
        /// Xác thực Magic Bytes (Chữ ký nhị phân ở đầu file).
        /// </summary>
        private static void ValidateMagicBytes(byte[] bytes, string contentType)
        {
            bool ok = contentType switch
            {
                "image/jpeg" => bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xD8,
                "image/png" => bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47,
                "image/webp" => bytes.Length >= 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46, // "RIFF"
                "image/gif" => bytes.Length >= 6 && bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46, // "GIF"
                _ => false
            };
            if (!ok) throw new InvalidOperationException("Chữ ký file không hợp lệ (Magic Bytes mismatch).");
        }

        private static string GetContentTypeFromExt(string ext) => ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "application/octet-stream"
        };
    }
}
