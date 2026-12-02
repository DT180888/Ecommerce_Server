# E-Commerce & CRM Backend API (.NET 8)

Hệ thống RESTful API cho nền tảng Thương mại Điện tử kết hợp CRM, xây dựng trên **ASP.NET Core 8 Minimal API** theo kiến trúc **Modular Monolith** kết hợp **Vertical Slice Architecture (CQRS / MediatR)**.

- **Repository Frontend:** [DT180888/ECOMMERCE_PROJECT](https://github.com/DT180888/ECOMMERCE_PROJECT)

---

## 1. Kiến trúc & Phân hệ Nghiệp vụ

Dự án được tách thành 2 module chính giao tiếp qua MediatR & Domain Events:

### Storefront Module (`Modules/Storefront/`)
- **Identity & Security:** Đăng ký/xác thực email, Đăng nhập JWT + Refresh Token xoay vòng, Quên/Đặt lại/Đổi mật khẩu, Sổ địa chỉ, Hồ sơ cá nhân, Quản trị Role & Permission (`Permissions.*`).
- **Catalog:** Sản phẩm, Biến thể SKU & ma trận thuộc tính, Danh mục (cây phân cấp, breadcrumb), Thương hiệu, Bộ sưu tập (Collections), Banner Hero Slides, Upload/dọn dẹp ảnh tạm (`wwwroot/uploads`).
- **Inventory:** Quản lý tồn kho (`QuantityOnHand`, `QuantityReserved`, `ReorderPoint`), cảnh báo sắp hết hàng, cập nhật giá/tồn/trạng thái SKU hàng loạt.
- **Ordering:** Giỏ hàng (đồng bộ `isSelected`, hợp nhất giỏ khách vãng lai `MergeCart`), Xem trước đơn hàng (`CheckoutPreview`), Đặt hàng, Quản lý đơn hàng & Vận đơn (Shipments), Dashboard KPI, Báo cáo chuyên sâu & Xuất CSV.
- **Payments:** Thanh toán chuyển khoản **VietQR / SePay**, Webhook đối soát thanh toán tự động có xác thực `SePay:ApiKey`.
- **Marketing:** Chương trình khuyến mãi (theo `%` hoặc số tiền cố định `VNĐ`, phạm vi toàn đơn/danh mục/sản phẩm), Sinh & Sưu tầm Coupon/Voucher, Đánh giá sản phẩm & Kiểm duyệt đánh giá.

### CRM Module (`Modules/CRM/`)
- **Customer 360°:** Tổng hợp hồ sơ, chỉ số chi tiêu/AOV, lịch sử đơn hàng, sổ địa chỉ, hoạt động gần đây, ghi chú CSKH (`Notes`) và gắn nhãn (`Tags`).
- **Support Tickets & RMA:** Phiếu hỗ trợ 2 chiều (Khách hàng ↔ Nhân viên CSKH), phân công xử lý, quy trình đổi/trả & hoàn tiền (`RMA`) có xác thực sở hữu đơn hàng.
- **Loyalty & Tiers:** Tích điểm, lịch sử biến động điểm (Ledger), cấu hình hạng thành viên (`Standard`, `Silver`, `Gold`, `Diamond`), điều chỉnh điểm thủ công.
- **RFM Segmentation & Abandoned Carts:** Tự động phân cụm khách hàng RFM, xuất CSV tập khách hàng, theo dõi giỏ hàng bỏ quên & gửi email nhắc thanh toán kèm mã ưu đãi.
- **Marketing Automation & Headless Ingestion:** Kịch bản gửi email tự động (`Birthday`, `DormantCustomer`) và cổng Webhook Ingestion (`/api/v1/crm/ingest/*`) xác thực bằng `Crm:IngestionApiKey` (fail-closed, so sánh constant-time).

### Background Workers
- `AbandonedCartRecoveryWorker`: Quét và nhắc giỏ hàng bỏ quên định kỳ.
- `RfmAndAutomationWorker`: Tính toán lại điểm RFM và chạy các kịch bản Automation.
- `TempImageCleanupService`: Dọn dẹp ảnh tải lên tạm thời không sử dụng.

---

## 2. Công nghệ & Thư viện

| Thành phần | Công nghệ / Phiên bản |
|---|---|
| Runtime & Web Framework | .NET 8.0, ASP.NET Core Minimal API |
| ORM & Cơ sở dữ liệu | Entity Framework Core 9.0, SQL Server |
| CQRS & Validation | MediatR 13.0, FluentValidation 12.0 |
| Xác thực & Phân quyền | ASP.NET Core Identity, JWT Bearer, Dynamic Policy RBAC (`Permissions.*`) |
| Thanh toán & Email | SePay VietQR + Webhook, SMTP Email |
| Tài liệu API | Swashbuckle / Swagger OpenAPI 9.0 |

---

## 3. Cấu trúc Thư mục

```text
ECommerce_BE/
├── ECommerce_API/
│   ├── Common/                     # Abstractions, ApiResponse, Behaviors, Contracts, Security (Permissions/RBAC)
│   ├── Infrastructure/             # DI, Identity & Seeding, Auth/JWT, Email, LocalImageStorage
│   ├── Middleware/                 # GlobalExceptionHandler
│   ├── Modules/
│   │   ├── Storefront/             # Catalog, Identity, Inventory, Marketing, Ordering, Payments, Domain, Persistence
│   │   └── CRM/                    # Customer360, Notes, Tags, Tickets/RMA, Loyalty, RFM, Automation, Ingestion, Workers
│   ├── Properties/launchSettings.json
│   ├── Program.cs                  # Composition root, CORS, Auth, Endpoint mapping, Auto-migrate & Seed
│   ├── appsettings.json            # Cấu hình nền (không chứa secret)
│   └── appsettings.Development.example.json
├── docs/                           # Tài liệu kiến trúc, đặc tả bộ lọc API & sơ đồ luồng (HTML)
├── .gitignore
└── README.md
```

---

## 4. Hướng dẫn Chạy Cục bộ (Local Development)

### Yêu cầu
- **.NET SDK 8.0+** (`dotnet --version`)
- **SQL Server** (LocalDB, Express hoặc SQL Server instance)

### Bước 1: Tạo file cấu hình môi trường Development
Sao chép file mẫu và chỉnh chuỗi kết nối SQL Server của máy bạn:

```bash
cd ECommerce_API
cp appsettings.Development.example.json appsettings.Development.json
```

> Lưu ý: `appsettings.Development.json` đã được đưa vào `.gitignore` — **không commit file chứa thông tin nhạy cảm lên Git**.

### Bước 2: Nạp các khóa bí mật bằng `dotnet user-secrets`
Project đã khai báo sẵn `<UserSecretsId>` trong `ECommerce_API.csproj`. Chạy các lệnh sau trong thư mục `ECommerce_API/`:

```bash
# Bắt buộc để chạy API & xác thực JWT
dotnet user-secrets set "ConnectionStrings:SqlServer" "Server=localhost;Database=ECommerce;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:Key" "THAY_BANG_CHUOI_BI_MAT_TOI_THIEU_32_KY_TU"

# Tùy chọn — Gửi Email xác thực / quên mật khẩu / nhắc giỏ hàng (SMTP)
dotnet user-secrets set "EmailSettings:SenderEmail" "your-email@gmail.com"
dotnet user-secrets set "EmailSettings:Password" "your-app-password"

# Tùy chọn — Thanh toán VietQR & Webhook SePay
dotnet user-secrets set "SePay:AccountNumber" "SO_TAI_KHOAN"
dotnet user-secrets set "SePay:AccountName" "TEN_CHU_TAI_KHOAN"
dotnet user-secrets set "SePay:ApiKey" "SEPAY_WEBHOOK_API_KEY"

# Tùy chọn — Cổng Webhook CRM Ingestion
dotnet user-secrets set "Crm:IngestionApiKey" "YOUR_CRM_INGESTION_SECRET"
```

### Bước 3: Khởi chạy Server
Khi chạy ở môi trường `Development`, ứng dụng tự động áp dụng EF Core Migrations và khởi tạo dữ liệu mẫu (`Seeding.cs` + `CrmSeeder.cs`):

```bash
dotnet run
```

- **HTTP:** `http://localhost:5152`
- **HTTPS:** `https://localhost:7051`
- **Swagger UI:** `http://localhost:5152/swagger`

#### Tài khoản mặc định (chỉ seed ở môi trường `Development`)
| Vai trò | Email | Mật khẩu |
|---|---|---|
| Admin (toàn quyền) | `admin@shop.local` | `Admin@12345` |
| Staff | `staff@shop.local` | `Staff@12345` |

---

## 5. Build & Triển khai (Production)

### Build / Publish
```bash
dotnet build ECommerce_API/ECommerce_API.csproj -c Release
dotnet publish ECommerce_API/ECommerce_API.csproj -c Release -o ./publish
```

### Biến môi trường cần thiết trên Production
Không dùng `appsettings.Development.json` hay mật khẩu seed mặc định trên Production. Thiết lập qua Environment Variables (dùng `__` thay cho `:`):
- `ASPNETCORE_ENVIRONMENT=Production`
- `ConnectionStrings__SqlServer`
- `Jwt__Key`
- `ApiBaseUrl` (VD: `https://api.yourdomain.com`)
- `Frontend__StorefrontUrl` (VD: `https://yourdomain.com` — dùng cho link xác thực email & đặt lại mật khẩu)
- `Cors__AllowedOrigins__0`, `Cors__AllowedOrigins__1`, ...
- `EmailSettings__SenderEmail`, `EmailSettings__Password`
- `SePay__Bank`, `SePay__AccountNumber`, `SePay__AccountName`, `SePay__ApiKey`
- `Crm__IngestionApiKey`
- `Seed__AdminEmail`, `Seed__AdminPassword` *(chỉ cần thiết lập cho lần khởi tạo Admin đầu tiên)*

---

## 6. Tài liệu Kỹ thuật đi kèm
Xem thêm chi tiết trong thư mục [`docs/`](./docs):
- `docs/architecture/`: Kiến trúc tổng thể & giải phẫu codebase.
- `docs/api/`: Đặc tả bộ lọc và sắp xếp bảng quản trị.
- `docs/diagrams/`: 10 sơ đồ luồng nghiệp vụ tương tác (Auth/RBAC, Catalog, Cart Merge, Checkout, Payments Webhook, CRM Loyalty/RFM, Workers...).
