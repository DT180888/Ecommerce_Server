# 📖 CẨM NANG GIẢI PHẪU MÃ NGUỒN THEO TỪNG FILE TỪ NGOÀI VÀO TRONG
## (FILE-BY-FILE CODEBASE ANATOMY & DEVELOPER ONBOARDING GUIDE)

> **Dự án**: E-Commerce & CRM Headless Platform (.NET 8/9 C#)  
> **Mục tiêu tài liệu**: Giúp bất kỳ ai (Developer mới, Giảng viên chấm thi, Tech Lead) khi mở source code đều biết chính xác: **File này để làm gì? Nằm ở đâu? Ai gọi nó? Nó gọi ai? Và tại sao không đặt ở chỗ khác?**

---

## 🧭 LỘ TRÌNH ĐỌC FILE (5 VÒNG TỪ NGOÀI VÀO TRONG)

```
[VÒNG 1: THƯ MỤC GỐC] ───► README.md, PLAN.md, docs/diagrams/
       │
       ▼
[VÒNG 2: CỔNG KHỞI ĐỘNG] ──► ECommerce_API.csproj, Program.cs, appsettings.json
       │
       ▼
[VÒNG 3: KHUNG XƯƠNG CHUNG] ─► Middleware/GlobalExceptionHandler.cs, Common/ (IEndpoint, Permissions, Events), Infrastructure/
       │
       ▼
[VÒNG 4: HAI KHỐI MACRO] ──► Modules/Storefront/ (MacroRegistration, StorefrontDbContext)
                             Modules/CRM/ (MacroRegistration, CrmDbContext, EventHandlers)
       │
       ▼
[VÒNG 5: TẾ BÀO TÍNH NĂNG] ─► Features/ (CreateOrderFromCart.cs, ListTickets.cs, v.v.)
```

---

## 1. VÒNG 1: Thư mục Gốc Solution & Hồ sơ Quản trị Dự án

Đây là những file nằm ngay ngoài cùng thư mục dự án `ECommerce_BE/`, là nơi người review nhìn vào đầu tiên để hiểu bức tranh dự án:

### 1.1. `README.md`
* **Vị trí**: `ECommerce_BE/README.md`
* **Vai trò**: Tấm danh thiếp của dự án.
* **Chứa gì?**:
  * Mô tả mục đích ứng dụng (Hệ thống E-Commerce & CRM).
  * Công nghệ chủ đạo (.NET 8/9, EF Core, SQL Server, JWT).
  * Hướng dẫn 3 bước để clone và chạy local (chạy migrations, update connection string, bấm F5).
* **Ai đọc?**: Bất kỳ lập trình viên nào lần đầu tiên clone repo về máy.

### 1.2. `PLAN.md`
* **Vị trí**: `ECommerce_BE/PLAN.md`
* **Vai trò**: Nhật ký kiểm toán hệ thống (System Audit) & Lộ trình hoàn thiện.
* **Chứa gì?**:
  * Bảng đánh giá hiện trạng từng module (Identity 100%, Catalog 100%, Inventory 100%, Ordering 100%, CRM 90%).
  * Tiến độ tổng quan (~92%).
  * Danh sách chi tiết các User Stories và Tasks đã hoàn thành hoặc đang chờ làm.
* **Tại sao quan trọng?**: Chứng minh dự án được quản lý chuyên nghiệp theo quy trình Agile/Scrum bài bản, không phải code tự phát.

### 1.3. Thư mục `docs/diagrams/`
* **Vị trí**: `ECommerce_BE/docs/diagrams/`
* **Vai trò**: Bộ 10 sơ đồ luồng nghiệp vụ tương tác bằng HTML trực quan.
* **Gồm những luồng nào?**:
  * `01_auth_rbac_flow.html`: Luồng đăng nhập, cấp JWT và kiểm tra quyền RBAC.
  * `02_catalog_products_flow.html`: Luồng quản lý danh mục và cấu trúc đa biến thể SKU.
  * `03_cart_merge_flow.html`: Luồng gộp giỏ hàng khách vãng lai khi đăng nhập.
  * `04_order_checkout_flow.html`: Luồng thanh toán, tính giá, trừ mã giảm giá.
  * `05_payments_webhook_flow.html`: Luồng xử lý Webhook SePay VietQR tự động.
  * `06_inventory_management_flow.html`: Luồng giữ kho (Reservation) và trừ kho an toàn.
  * `07_marketing_promotions_flow.html`: Luồng áp dụng coupon và duyệt review.
  * `08_crm_loyalty_rfm_flow.html`: Luồng tích điểm thành viên và phân khúc khách hàng RFM.
  * `09_workers_stats_reports_flow.html`: Luồng báo cáo doanh thu và tác vụ nền.
  * `10_image_upload_storage_flow.html`: Luồng upload ảnh và dọn dẹp ảnh tạm.
* **Tác dụng**: Giúp người xem nắm bắt luồng nghiệp vụ chỉ bằng cách mở trình duyệt click xem sơ đồ động trước khi đọc một dòng code nào.

---

## 2. VÒNG 2: Cổng Khởi Động & Cấu Hình Ứng Dụng (Host & Config)

Đây là các file thiết lập môi trường runtime, đóng gói thư viện và kích hoạt máy chủ Web API:

### 2.1. `ECommerce_API.csproj`
* **Vị trí**: `ECommerce_BE/ECommerce_API/ECommerce_API.csproj`
* **Vai trò**: File định nghĩa gói phần mềm và phiên bản nền tảng.
* **Các thư viện chủ đạo được khai báo**:
  * `Microsoft.NET.Sdk.Web` với `<TargetFramework>net8.0</TargetFramework>`.
  * `Microsoft.EntityFrameworkCore` & `Microsoft.EntityFrameworkCore.SqlServer` (`v9.0.10`): Tầng truy cập CSDL thế hệ mới nhất.
  * `MediatR` (`v13.0.0`): Trọng tài điều phối Command/Query theo mô hình CQRS.
  * `FluentValidation` & `FluentValidation.DependencyInjectionExtensions` (`v12.0.0`): Kiểm tra tính hợp lệ dữ liệu.
  * `Microsoft.AspNetCore.Authentication.JwtBearer` (`v8.0.20`): Cơ chế xác thực Token bảo mật.
  * `Swashbuckle.AspNetCore` (`v9.0.6`): Tạo tài liệu giao diện Swagger UI tương tác.

### 2.2. `Program.cs`
* **Vị trí**: `ECommerce_BE/ECommerce_API/Program.cs`
* **Vai trò**: Điểm xuất phát của toàn bộ máy chủ (Composition Root).
* **Cấu trúc tinh gọn**: Thay vì nhồi nhét hàng nghìn dòng code, `Program.cs` được thiết kế theo chuẩn module hóa:
  ```csharp
  // 1. Nạp hạ tầng (DbContexts, Identity, Auth)
  builder.Services.AddInfrastructure(builder.Configuration);

  // 2. Kích hoạt 2 Đại Phân hệ Macro (Storefront & CRM)
  builder.Services.AddCrmMacroModule(builder.Configuration);
  builder.Services.AddStorefrontMacroModule(builder.Configuration);

  // 3. Tự động quét và đăng ký DI cho Handler, Validator, Service
  builder.Services.AddAssemblyScannedServices();

  // 4. Tự động quét và đăng ký Minimal API Endpoints
  builder.Services.AddEndpoints();

  // 5. Cấu hình Pipeline Middleware
  app.UseExceptionHandler(); // Bắt lỗi toàn cục RFC 7807
  app.UseCors("FrontendPolicy"); // Cho phép cổng 5173 và 5174
  app.UseAuthentication();
  app.UseAuthorization();
  app.MapEndpoints(); // Mở cổng toàn bộ API
  ```

### 2.3. `appsettings.json` & `appsettings.Development.json`
* **Vị trí**: `ECommerce_BE/ECommerce_API/appsettings.json`
* **Vai trò**: Nơi lưu giữ các tham số cấu hình hệ thống:
  * `ConnectionStrings:SqlServer`: Chuỗi kết nối đến Microsoft SQL Server.
  * `Jwt`: Chứa khóa bí mật (`Key`), thời hạn (`ExpiryInMinutes`), tên định danh (`Issuer`, `Audience`).
  * `SePay`: Cấu hình Webhook Token và API Key kết nối cổng ngân hàng Sacombank VietQR.
  * `Email`: Cấu hình máy chủ SMTP (Host, Port, Username, Password) để gửi email tự động.

---

## 3. VÒNG 3: Khung Xương Dùng Chung & Hạ Tầng (Cross-Cutting Infrastructure)

Những file nằm trong `Common/`, `Middleware/` và `Infrastructure/` đóng vai trò là "nền móng kỹ thuật", cung cấp tiện ích cho toàn bộ các module:

### 3.1. `Middleware/GlobalExceptionHandler.cs`
* **Vị trí**: `ECommerce_API/Middleware/GlobalExceptionHandler.cs`
* **Vai trò**: Bộ lọc bắt lỗi toàn cục kế thừa `IExceptionHandler` của .NET 8/9.
* **Cách hoạt động**:
  * Khi có bất kỳ Exception nào bắn ra từ bất kỳ tầng nào:
    * `ValidationException` ➔ Trả về HTTP 400 kèm chi tiết từng trường vi phạm.
    * `KeyNotFoundException` ➔ Trả về HTTP 404 (Không tìm thấy bản ghi).
    * `InvalidOperationException` ➔ Trả về HTTP 422 (Vi phạm logic nghiệp vụ).
    * Ngoại lệ chưa lường trước ➔ Trả về HTTP 500 kèm mã `TraceId` ẩn danh, ghi log chi tiết phục vụ debug.
  * **Tác dụng**: Giúp toàn bộ codebase sạch bóng các khối `try-catch` lặp đi lặp lại.

### 3.2. `Common/Abstractions/IEndpoint.cs`
* **Vị trí**: `ECommerce_API/Common/Abstractions/IEndpoint.cs`
* **Nội dung code**:
  ```csharp
  public interface IEndpoint
  {
      void MapEndpoint(IEndpointRouteBuilder app);
  }
  ```
* **Tác dụng**: Bản hợp đồng trừu tượng hóa. Bất kỳ tính năng nào muốn trở thành một API HTTP chỉ cần cài đặt interface này.

### 3.3. `Common/Extensions/EndpointExtensions.cs`
* **Vị trí**: `ECommerce_API/Common/Extensions/EndpointExtensions.cs`
* **Cơ chế hoạt động**:
  * `AddEndpoints()`: Dùng kỹ thuật Reflection quét qua toàn bộ Assembly dự án khi khởi động, tự động tìm thấy 189 class cài đặt `IEndpoint` và đăng ký vào DI Container.
  * `MapEndpoints()`: Tự động gọi hàm `MapEndpoint()` trên từng class để mở route lên Web Server.

### 3.4. `Common/Extensions/DependencyInjectionScanning.cs`
* **Vị trí**: `ECommerce_API/Common/Extensions/DependencyInjectionScanning.cs`
* **Cơ chế hoạt động**:
  * Định nghĩa các Attribute: `[RegisterScoped]`, `[RegisterTransient]`, `[RegisterSingleton]`.
  * Tự động quét và đăng ký tất cả các Service vào Interface tương ứng mà không cần viết lệnh `services.AddScoped<IX, X>()` thủ công.
  * Kích hoạt MediatR và tự động chèn `ValidationBehavior` vào pipeline xử lý.

### 3.5. `Common/Behaviors/ValidationBehavior.cs`
* **Vị trí**: `ECommerce_API/Common/Behaviors/ValidationBehavior.cs`
* **Cơ chế hoạt động**:
  * Cài đặt `IPipelineBehavior<TRequest, TResponse>` của MediatR.
  * Mọi Command hoặc Query trước khi được Handler tiếp nhận bắt buộc phải đi qua file này. File này sẽ gọi `FluentValidation`. Nếu dữ liệu vi phạm (ví dụ: số điện thoại sai, giá < 0), nó lập tức quăng lỗi `ValidationException` chặn đứng request ngay tại cửa ngõ.

### 3.6. `Common/Security/Permissions.cs`
* **Vị trí**: `ECommerce_API/Common/Security/Permissions.cs`
* **Vai trò**: "Bảng từ điển" toàn bộ quyền hạn của hệ thống.
* **Chứa các hằng số**:
  * `Permissions.Orders.View`, `Permissions.Orders.Manage`, `Permissions.Orders.Cancel`.
  * `Permissions.Catalog.Create`, `Permissions.Catalog.Edit`, `Permissions.Catalog.Delete`.
  * `Permissions.CRM.ViewTickets`, `Permissions.CRM.ReplyTickets`, `Permissions.CRM.ManageRFM`.
* **Cơ chế đi kèm**: `PermissionPolicyProvider.cs` và `PermissionAuthorizationHandler.cs` tự động dịch các quyền này thành Policy kiểm tra JWT Claim khi có request đến.

### 3.7. `Common/Contracts/Events/`
* **Vị trí**: `ECommerce_API/Common/Contracts/Events/`
* **Gồm các file**:
  * `IIntegrationEvent.cs`: Kế thừa `MediatR.INotification`, đóng vai trò là hợp đồng sự kiện chung.
  * `OrderPlacedIntegrationEvent.cs`: Mang thông tin đơn hàng vừa được tạo thành công.
  * `CustomerRegisteredIntegrationEvent.cs`: Mang thông tin người dùng vừa đăng ký thành công.
  * `OrderStatusChangedIntegrationEvent.cs`: Mang thông tin trạng thái đơn vừa thay đổi (Delivered, Cancelled, Paid).
* **Tác dụng**: Cầu nối duy nhất cho phép Storefront gửi tin nhắn sang CRM mà không cần gọi trực tiếp code của nhau.

### 3.8. `Infrastructure/DependencyInjection.cs`
* **Vị trí**: `ECommerce_API/Infrastructure/DependencyInjection.cs`
* **Vai trò**: Nơi cấu hình kỹ thuật sâu tầng dưới:
  * Đăng ký 2 DbContext với **2 Schema riêng biệt trong cùng Database**:
    * `StorefrontDbContext` ➔ Schema `ecom`, quản lý bảng lịch sử `__EFMigrationsHistory_Storefront`.
    * `CrmDbContext` ➔ Schema `crm`, quản lý bảng lịch sử `__EFMigrationsHistory_Crm`.
  * Cấu hình giải mã và thẩm định chữ ký JWT (`AddJwtBearer`).
  * Đăng ký ASP.NET Core Identity Core cho tài khoản và mật khẩu.

---

## 4. VÒNG 4: Hai Khối Phân Hệ Nghiệp Vụ (Macro-Modules & Persistence)

Đây là nơi chứa toàn bộ tri thức kinh doanh (Business Domain) của hệ sinh thái:

### 4.1. Phân hệ Thương Mại (Storefront Macro-Module)
Nằm trong thư mục `Modules/Storefront/`:

* **`StorefrontMacroRegistration.cs`**:
  * Nhận `IServiceCollection` và gọi nạp lần lượt 6 phân hệ con: `AddCatalogModule()`, `AddInventoryModule()`, `AddOrderingModule()`, `AddMarketingModule()`, `AddPaymentsModule()`, `AddIdentityModule()`.
* **`Persistence/StorefrontDbContext.cs`**:
  * Kế thừa `IdentityDbContext<IdentityUser>`.
  * Khai báo các `DbSet`: `Products`, `ProductSkus`, `Categories`, `Brands`, `Collections`, `Inventories`, `Orders`, `OrderItems`, `Coupons`, `ProductReviews`.
  * Cấu hình Concurrency Token (`RowVersion`) cho bảng `Inventories` để ngăn chặn Race condition bán quá tồn.
* **Các thư mục Bounded Context con**:
  * `Catalog/`: Danh mục cây, thuộc tính động, sản phẩm, đa biến thể SKU.
  * `Inventory/`: Nghiệp vụ tra cứu tồn kho, điều chỉnh kho, giữ hàng 2 giai đoạn (Reservation).
  * `Ordering/`: Giỏ hàng, gộp giỏ hàng vãng lai (`MergeCart`), đặt hàng (`Checkout`), trạng thái đơn, vận chuyển.
  * `Marketing/`: Quản lý chương trình khuyến mãi, sinh mã coupon hàng loạt, kiểm duyệt review.
  * `Payments/`: Tích hợp SePay VietQR, Callback, Webhook IPN xử lý bất đồng bộ.

### 4.2. Phân hệ Quản Trị Khách Hàng (CRM Macro-Module)
Nằm trong thư mục `Modules/CRM/`:

* **`CrmMacroRegistration.cs`**:
  * Đóng gói toàn bộ phân hệ CRM. Chú thích code ghi rõ: *"Ready for standalone extraction as a dedicated microservice"* (Sẵn sàng tách thành Microservice độc lập bất kỳ lúc nào).
* **`Persistence/CrmDbContext.cs`**:
  * Khai báo các `DbSet` CSKH chuyên sâu: `Customers`, `CustomerNotes`, `CustomerTags`, `SupportTickets`, `TicketMessages`, `RmaRequests`, `UserLoyaltyProfiles`, `LoyaltyPointLedgers`, `CustomerRfmScores`, `CartRecoveryLogs`, `AutomationTriggers`.
* **`EventHandlers/` (Cầu nối Lắng nghe Sự kiện)**:
  * `CustomerRegisteredCrmHandler.cs`: Đón nhận sự kiện người dùng mới đăng ký bên Storefront ➔ Tự động tạo hồ sơ khách hàng bên CRM, khởi tạo ví điểm thưởng Loyalty ban đầu.
  * `OrderPlacedCrmHandler.cs`: Đón nhận sự kiện đặt hàng thành công ➔ Tự động cập nhật tổng chi tiêu của khách, tích điểm thưởng theo giá trị đơn, kiểm tra xem đơn hàng này có giải cứu một giỏ hàng bỏ quên nào trước đó không để ghi nhận log.
  * `OrderStatusChangedCrmHandler.cs`: Đón nhận sự kiện thay đổi trạng thái đơn (Hoàn tất/Hủy) ➔ Cập nhật trạng thái đổi trả (RMA) hoặc cập nhật ticket hỗ trợ liên quan.

---

## 5. VÒNG 5: Cấu Trúc Giải Phẫu Một Lát Cắt Tính Năng (Feature Slice Anatomy)

Dự án áp dụng **Vertical Slice Architecture** theo mô hình **REPR** (Request - Endpoint - Process - Response). 

Hãy giải phẫu file mẫu mực quan trọng nhất hệ thống:  
📁 `Modules/Storefront/Ordering/Features/Orders/CreateOrderFromCart.cs`

Mở file này ra, bạn sẽ thấy nó chứa trọn vẹn **6 thành phần cấu tạo** của 1 tính năng khép kín từ trên xuống dưới:

```
┌────────────────────────────────────────────────────────────────────────┐
│  CreateOrderFromCart.cs                                               │
├────────────────────────────────────────────────────────────────────────┤
│  1. Request DTO       : public record CreateOrderRequest(...)          │
│  2. Validator         : public class CreateOrderValidator : Abstract...│
│  3. MediatR Command   : public record CreateOrderCommand(...) : IRe... │
│  4. Business Handler  : internal class CreateOrderHandler : IReques... │
│                         ├── Mở Database Transaction                     │
│                         ├── Kiểm tra giỏ hàng                          │
│                         ├── Giữ kho tạm thời (Inventory Reservation)   │
│                         ├── Khấu trừ Voucher hợp lệ                    │
│                         ├── Lưu Orders & OrderItems                    │
│                         ├── Xóa giỏ hàng                                │
│                         ├── Commit Transaction                         │
│                         └── Phát sự kiện OrderPlacedIntegrationEvent    │
│  5. Response DTO      : public record OrderResponse(...)               │
│  6. Minimal Endpoint  : public class Endpoint : IEndpoint               │
│                         └── app.MapPost("api/v1/orders/checkout", ...)  │
└────────────────────────────────────────────────────────────────────────┘
```

### Tại sao tổ chức như vậy lại vượt trội?
* **Khả năng định vị cực nhanh**: Khi xảy ra lỗi ở tính năng Tạo đơn hàng, dev chỉ cần mở duy nhất file `CreateOrderFromCart.cs`. Không cần phải nhảy qua 6 file ở 4 tầng khác nhau.
* **Xóa tính năng an toàn**: Nếu bỏ tính năng này, chỉ cần xóa duy nhất 1 file `CreateOrderFromCart.cs`, toàn bộ Endpoint, Validator, Handler và DTO tự động biến mất sạch sẽ, không để lại "rác code" ở bất kỳ đâu trong hệ thống.

---

## 6. SƠ ĐỒ ĐỊNH VỊ NHANH: "Muốn sửa tính năng X thì mở file nào?"

| Nghiệp vụ cần can thiệp | Đường dẫn File chính xác cần mở |
| :--- | :--- |
| **Đổi logic kiểm tra Token / Mật khẩu** | `Infrastructure/DependencyInjection.cs` & `Common/Security/IdentityExtensions.cs` |
| **Sửa / Thêm quyền hạn quản trị mới** | `Common/Security/Permissions.cs` |
| **Đổi cấu trúc lỗi trả về cho Frontend** | `Middleware/GlobalExceptionHandler.cs` & `Common/Models/ApiResponse.cs` |
| **Thay đổi quy tắc đặt hàng / tính tiền** | `Modules/Storefront/Ordering/Features/Orders/CreateOrderFromCart.cs` |
| **Sửa logic giữ kho / trừ kho chống âm** | `Modules/Storefront/Inventory/Features/UpdateInventory.cs` & `StorefrontDbContext.cs` |
| **Sửa logic Webhook cổng VietQR SePay** | `Modules/Storefront/Payments/Features/PaymentWebhook.cs` |
| **Thay đổi cách tính điểm Loyalty** | `Modules/CRM/Features/Loyalty/AdjustLoyaltyPoints.cs` & `Modules/CRM/EventHandlers/OrderPlacedCrmHandler.cs` |
| **Sửa thuật toán phân nhóm khách hàng RFM** | `Modules/CRM/Features/Rfm/GetRfmSegments.cs` |
| **Sửa giao tiếp Ticket chăm sóc khách hàng** | `Modules/CRM/Features/Tickets/TicketInteractions.cs` |
| **Thêm API Endpoint mới vào hệ thống** | Tạo 1 file mới trong `Features/`, cài đặt `IEndpoint` (hệ thống tự động nhận diện qua `EndpointExtensions.cs`) |

