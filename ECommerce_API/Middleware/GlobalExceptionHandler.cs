using System;
using ECommerce_API.Common.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ECommerce_API.Middleware
{
    /// <summary>
    /// Middleware xử lý và chuẩn hóa toàn bộ lỗi (Ngoại lệ) chưa được bắt trong toàn hệ thống.
    /// Kế thừa interface <see cref="IExceptionHandler"/> của ASP.NET Core (.NET 8/9),
    /// hoạt động như một "Tấm lưới an toàn tập trung" (Centralized Safety Net) ở tầng ngoài cùng của HTTP Pipeline.
    /// </summary>
    /// <remarks>
    /// Lợi ích kiến trúc:
    /// 1. Loại bỏ hoàn toàn nhu cầu viết các khối try-catch lặp đi lặp lại ở Controller/Endpoint/Handler.
    /// 2. Chuẩn hóa 100% dữ liệu trả về cho Frontend theo chuẩn ApiResponse duy nhất.
    /// 3. Bảo mật: Che giấu thông tin StackTrace/SQL nhạy cảm khi có lỗi sập server (HTTP 500).
    /// </remarks>
    public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        /// <summary>
        /// Phương thức tiếp nhận ngoại lệ khi có lỗi văng ra từ bất kỳ tầng nào (Pipeline/Endpoint/MediatR/EF Core).
        /// </summary>
        /// <param name="httpContext">Ngữ cảnh HTTP hiện tại của request.</param>
        /// <param name="exception">Ngoại lệ lỗi thực tế bị ném ra.</param>
        /// <param name="cancellationToken">Token hủy tác vụ bất đồng bộ.</param>
        /// <returns>
        /// Trả về <c>true</c> để báo hiệu cho ASP.NET Core biết lỗi đã được xử lý an toàn (không để sập tiến trình).
        /// </returns>
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            // BƯỚC 1: Ghi vết lỗi chi tiết (kèm StackTrace) vào hệ thống Log nội bộ để lập trình viên theo dõi/debug
            logger.LogError(exception, "Unhandled exception occurred: {Message}", exception.Message);

            int statusCode;
            ApiResponse response;

            // BƯỚC 2: Phân loại ngoại lệ để ánh xạ sang mã HTTP Status Code và định dạng phản hồi phù hợp
            
            // NHÁNH 1: Lỗi dữ liệu nhập vào không hợp lệ từ FluentValidation (Do ValidationBehavior ném ra)
            if (exception is FluentValidation.ValidationException valEx)
            {
                statusCode = StatusCodes.Status422UnprocessableEntity; // HTTP 422: Dữ liệu đúng cú pháp nhưng sai ngữ nghĩa nghiệp vụ
                
                // Gom nhóm các lỗi theo từng tên trường (PropertyName) để Frontend dễ dàng map vào từng ô input trên form
                var errors = valEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray()
                    );

                response = ApiResponse.Fail("Dữ liệu không hợp lệ (Validation Error)", errors);
            }
            else
            {
                // NHÁNH 2: Các ngoại lệ nghiệp vụ và lỗi hệ thống thông qua Pattern Matching (Switch Expression)
                var (code, title, detail) = exception switch
                {
                    // 2.1. Không tìm thấy tài nguyên theo Id trong Database (VD: Tìm ID không tồn tại)
                    KeyNotFoundException => (StatusCodes.Status404NotFound, "Resource Not Found", exception.Message),

                    // 2.2. Vi phạm quy tắc nghiệp vụ hệ thống (VD: Hết hàng trong kho, đơn đã thanh toán không thể hủy)
                    InvalidOperationException => (StatusCodes.Status400BadRequest, "Bad Request", exception.Message),

                    // 2.3. Cố tình truy cập tài nguyên bị cấm hoặc không thuộc quyền sở hữu của user
                    UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized", "You are not authorized to perform this action."),

                    // 2.4. NHÁNH MẶC ĐỊNH: Lỗi crash hệ thống ngoài mong muốn (NullReference, mất kết nối DB, v.v.)
                    // ĐẶC BIỆT: Không để lộ message lỗi thật ra ngoài client để phòng chống tấn công dò quét lỗ hổng
                    _ => (StatusCodes.Status500InternalServerError, "Server Error", "An unexpected error occurred on the server.")
                };

                statusCode = code;
                response = ApiResponse.Fail(title, detail);
            }

            // BƯỚC 3: Thiết lập mã HTTP Status và xuất dữ liệu JSON chuẩn ApiResponse về cho Client
            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);

            // Báo cho runtime biết exception đã được xử lý trọn vẹn
            return true;
        }
    }
}
