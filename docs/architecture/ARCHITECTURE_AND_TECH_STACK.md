# 🏗️ KIẾN TRÚC DỰ ÁN & KỸ THUẬT ÁP DỤNG (E-COMMERCE & CRM PLATFORM)

> **Tài liệu Kỹ thuật Hệ thống Backend (.NET 8/9 C#)**  
> **Dự án**: Nền tảng Thương mại Điện tử Đa kênh & Hệ quản trị Khách hàng (Headless E-Commerce & CRM)  
> **Tác giả / Nhóm phát triển**: HUTECH DACS Team  

---

## 📑 MỤC LỤC
1. [Tổng quan Kiến trúc Hệ thống](#1-tổng-quan-kiến-trúc-hệ-thống)
2. [Các Mô hình Thiết kế Kiến trúc (Architectural Patterns)](#2-các-mô-hình-thiết-kế-kiến-trúc-architectural-patterns)
   - [2.1. Modular Monolith Architecture](#21-modular-monolith-architecture)
   - [2.2. Vertical Slice Architecture (VSA) & REPR Pattern](#22-vertical-slice-architecture-vsa--repr-pattern)
   - [2.3. CQRS Pattern (Command Query Responsibility Segregation)](#23-cqrs-pattern-command-query-responsibility-segregation)
   - [2.4. In-Process Event-Driven Architecture](#24-in-process-event-driven-architecture)
   - [2.5. Dual DbContext Pattern](#25-dual-dbcontext-pattern)
3. [Các Kỹ thuật Chuyên sâu & Giải pháp Công nghệ](#3-các-kỹ-thuật-chuyên-sâu--giải-pháp-công-nghệ)
   - [3.1. Minimal APIs & Reflection-based Auto-Scanning](#31-minimal-apis--reflection-based-auto-scanning)
   - [3.2. Chống Race Condition & Bán Quá Tồn (Inventory Concurrency Control)](#32-chống-race-condition--bán-quá-tồn-inventory-concurrency-control)
   - [3.3. Bảo mật, Xác thực JWT & Phân quyền RBAC Hạt mịn (Fine-grained RBAC)](#33-bảo-mật-xác-thực-jwt--phân-quyền-rbac-hạt-mịn-fine-grained-rbac)
   - [3.4. Tích hợp Thanh toán Tự động VietQR / SePay & Webhook Idempotency](#34-tích-hợp-thanh-toán-tự-động-vietqr--sepay--webhook-idempotency)
   - [3.5. Background Processing & Hosted Services](#35-background-processing--hosted-services)
   - [3.6. Global Error Handling theo Chuẩn RFC 7807 (ProblemDetails)](#36-global-error-handling-theo-chuẩn-rfc-7807-problemdetails)
4. [Sơ đồ Cấu trúc Thư mục Solution](#4-sơ-đồ-cấu-trúc-thư-mục-solution)

---

## 1. Tổng quan Kiến trúc Hệ thống

Hệ thống được thiết kế theo định hướng **Headless Commerce & CRM**, phục vụ đồng thời hai ứng dụng Client độc lập thông qua giao thức RESTful API:
1. **Storefront Client (`ecommerce-client`)**: Ứng dụng dành cho khách hàng đầu cuối (tìm kiếm sản phẩm, quản lý giỏ hàng, đặt hàng, thanh toán QR, theo dõi đơn, gửi ticket hỗ trợ, xem điểm thưởng).
2. **CRM & Admin Portal (`crm-admin`)**: Bảng điều khiển quản trị viên và nhân viên chăm sóc khách hàng (Customer 360, Helpdesk Ticket, Quản lý kho đa SKU, Thiết lập khuyến mãi, Phân khúc RFM, Thu hồi giỏ hàng bỏ quên, Báo cáo & Thống kê doanh thu).

```mermaid
flowchart TD
    subgraph Frontend_Clients ["🖥️ Frontend Layer (Monorepo Apps)"]
        ClientApp["🛒 Storefront Client (Next.js / Vite)\nPort 5173"]
        AdminApp["🛡️ CRM Admin Portal (React / AntD)\nPort 5174"]
    end

    subgraph API_Gateway ["🚪 ASP.NET Core Web API Host"]
        Middleware["Middlewares (CORS, JWT Auth, Global Exception RFC 7807, Logging)"]
        MinimalApis["Auto-Scanned Minimal APIs (IEndpoint)"]
    end

    subgraph Macro_Modules ["📦 Modular Monolith Core"]
        subgraph Storefront_Module ["🛍️ Storefront Macro-Module"]
            Mod_Identity["Identity & Auth"]
            Mod_Catalog["Catalog (Products/SKUs/Categories)"]
            Mod_Ordering["Ordering & Cart Merge"]
            Mod_Inventory["Inventory & Stock Reservation"]
            Mod_Payments["Payments (VietQR / Gateways)"]
            Mod_Marketing["Marketing & Reviews"]
        end

        subgraph CRM_Module ["👥 CRM Macro-Module"]
            Mod_Customer360["Customer 360 & Tagging"]
            Mod_Tickets["Tickets & Support RMA"]
            Mod_Loyalty["Loyalty Points Ledger"]
            Mod_RFM["RFM Segmentation Engine"]
            Mod_Abandoned["Abandoned Cart Recovery"]
            Mod_Automation["Automation Triggers"]
        end
    end

    subgraph Persistence_Layer ["💾 Persistence & Data Access"]
        StorefrontCtx[("StorefrontDbContext\n(Catalog, Orders, Inventory, Users)")]
        CrmCtx[("CrmDbContext\n(Tickets, RFM, Loyalty, Notes)")]
    end

    subgraph External_Services ["🌐 External Integrations"]
        SePay["💳 SePay VietQR (Webhook IPN)"]
        SMTP["📧 SMTP Mail Server (Order Emails / Invoices)"]
        Storage["📁 File Storage (Local wwwroot / Cloudinary)"]
    end

    ClientApp -->|HTTP REST / JSON| Middleware
    AdminApp -->|HTTP REST / JSON| Middleware
    Middleware --> MinimalApis
    MinimalApis --> Storefront_Module
    MinimalApis --> CRM_Module

    Storefront_Module -.->|In-Process MediatR Events| CRM_Module
    Storefront_Module --> StorefrontCtx
    CRM_Module --> CrmCtx

    Mod_Payments <-->|IPN Webhook| SePay
    Storefront_Module --> SMTP
    CRM_Module --> SMTP
    Storefront_Module --> Storage
```

---

## 2. Các Mô hình Thiết kế Kiến trúc (Architectural Patterns)

### 2.1. Modular Monolith Architecture
* **Định nghĩa**: Hệ thống được đóng gói thành một ứng dụng triển khai duy nhất (Single Deployable Unit) nhưng bên trong chia tách rạch ròi thành các **Bounded Contexts** (theo Domain-Driven Design).
* **Ứng dụng trong dự án**:
  * Chia thành 2 **Macro-Modules**: `Modules/Storefront` và `Modules/CRM`.
  * Mỗi module có ranh giới nghiệp vụ riêng, sở hữu contracts, services và DbContext riêng biệt.
  * **Lợi ích**: Tốc độ phát triển nhanh, không chịu độ trễ mạng như Microservices nhưng vẫn giữ code rành mạch, không bị rối loạn phụ thuộc ("Big Ball of Mud"), sẵn sàng tách thành Microservices độc lập khi lượng truy cập tăng vọt.

### 2.2. Vertical Slice Architecture (VSA) & REPR Pattern
* Thay vì chia code theo tầng ngang truyền thống (Controllers, Services, Repositories khiến mỗi lần thêm tính năng phải nhảy qua 4-5 thư mục), dự án áp dụng **Vertical Slice Architecture**.
* Mỗi lát cắt tính năng (Feature Slice) tổ chức theo chuẩn **REPR** (Request - Endpoint - Process - Response):
  ```text
  Modules/Storefront/Ordering/Features/Orders/CreateOrderFromCart.cs
  ├── CreateOrderRequest (Request DTO)
  ├── CreateOrderCommand : IRequest<OrderResponse> (MediatR Command)
  ├── CreateOrderHandler : IRequestHandler<CreateOrderCommand, ...> (Business Logic)
  ├── OrderResponse (Response DTO)
  └── Endpoint : IEndpoint (Minimal API Registration)
  ```
* **Lợi ích**: Tính đóng gói cao (High Cohesion), cô lập rủi ro (Low Coupling). Sửa tính năng Đặt hàng không bao giờ gây ảnh hưởng đến tính năng Đăng nhập hay Duyệt đánh giá.

### 2.3. CQRS Pattern (Command Query Responsibility Segregation)
Dự án phân tách triệt để luồng **Ghi (Commands)** và luồng **Đọc (Queries)** thông qua thư viện **MediatR**:
* **Commands (`IRequest<T>`)**: Đại diện cho các tác vụ thay đổi trạng thái (Tạo đơn, Trừ kho, Cập nhật trạng thái vé, Đổi mật khẩu). Xử lý qua giao dịch Database (Transaction), kiểm tra Invariants và phát tán Domain Events.
* **Queries (`IRequest<T>`)**: Đại diện cho tác vụ truy vấn dữ liệu (Xem chi tiết sản phẩm, Lọc danh sách đơn, Thống kê doanh thu). Sử dụng Entity Framework Core với cờ `.AsNoTracking()`, tối ưu hóa tốc độ đọc và giảm tải bộ nhớ cache của ORM.

### 2.4. In-Process Event-Driven Architecture
Để đảm bảo các module không bị liên kết cứng (tight-coupling) với nhau, giao tiếp liên module diễn ra thông qua **Domain Events** (In-Process MediatR Notifications):
* **Ví dụ thực tế**: Khi khách hàng đặt đơn thành công trong `Modules/Storefront/Ordering`, hệ thống phát ra sự kiện `OrderPlacedEvent`.
* **Phản ứng bất đồng bộ**:
  * `OrderEmailHandler` gửi email hóa đơn cho khách hàng.
  * `CrmIngestionHandler` trong module CRM nhận sự kiện để cập nhật thông tin Customer 360 và ghi nhận giao dịch.
  * `LoyaltyPointsHandler` trong module CRM tích điểm thành viên theo giá trị đơn hàng.
* Bộ xử lý đơn hàng hoàn toàn không cần biết CRM tồn tại, đảm bảo nguyên lý **Single Responsibility** và **Open-Closed Principle**.

### 2.5. Dual DbContext Pattern
Hệ thống sử dụng hai DbContext độc lập cùng trỏ tới cơ sở dữ liệu:
1. **`StorefrontDbContext`**: Quản lý các thực thể cốt lõi của sàn: `Users`, `Products`, `ProductSkus`, `Categories`, `Orders`, `OrderItems`, `Inventories`, `Coupons`, `Reviews`.
2. **`CrmDbContext`**: Quản lý các thực thể nghiệp vụ khách hàng chuyên sâu: `Customers`, `SupportTickets`, `TicketMessages`, `CustomerNotes`, `CustomerTags`, `LoyaltyPointLedger`, `CustomerRfmScores`, `AutomationTriggers`.
* **Lợi ích**: Tránh hiện tượng "God Context" phình to hàng trăm DbSet, giúp Migration nhanh chóng, dễ phân quyền truy cập dữ liệu và tối ưu hiệu năng Query.

---

## 3. Các Kỹ thuật Chuyên sâu & Giải pháp Công nghệ

### 3.1. Minimal APIs & Reflection-based Auto-Scanning
Dự án không dùng Controller truyền thống mà sử dụng **ASP.NET Core Minimal APIs** kết hợp Interface trừu tượng hóa:
* **Interface `IEndpoint`**:
  ```csharp
  public interface IEndpoint
  {
      void MapEndpoint(IEndpointRouteBuilder app);
  }
  ```
* **Extension `AddEndpoints()` & `MapEndpoints()`**:
  * Khi ứng dụng khởi động, cơ chế Reflection tự động quét toàn bộ Assembly, tìm kiếm các class cài đặt `IEndpoint` và đăng ký vào DI Container.
  * Giảm tối đa mã lặp (boilerplate code), tăng tốc độ khởi động (startup time) và tối ưu hóa Routing Performance.

### 3.2. Chống Race Condition & Bán Quá Tồn (Inventory Concurrency Control)
Xử lý bài toán hàng trăm khách hàng cùng lúc bấm nút mua 1 sản phẩm có số lượng tồn kho giới hạn:
* **Mô hình Giữ kho 2 giai đoạn (Two-Phase Stock Reservation)**:
  1. **Phase 1: Reserve (Giữ kho)**: Khi tạo đơn hàng (`CreateOrderFromCart`), số lượng hàng được chuyển từ `AvailableStock` sang `ReservedStock`. Trạng thái giữ kho có thời hạn (Timeout, ví dụ 15 phút).
  2. **Phase 2: Commit (Khấu trừ thực tế)**: Khi đơn hàng nhận được Webhook thanh toán thành công (`PaymentSucceeded`), số lượng giữ kho mới chính thức bị trừ khỏi tồn thực (`TotalStock`).
* **Optimistic Concurrency Control (Khóa lạc quan)**:
  * Sử dụng trường Concurrency Token / `RowVersion` trong bảng `Inventories`.
  * Nếu 2 giao dịch cùng lúc cố gắng trừ kho một SKU, EF Core sẽ bắn ra `DbUpdateConcurrencyException`, giao dịch thứ hai sẽ bị từ chối an toàn thay vì ghi đè gây âm kho.

### 3.3. Bảo mật, Xác thực JWT & Phân quyền RBAC Hạt mịn (Fine-grained RBAC)
* **Xác thực (Authentication)**: Dựa trên chuẩn **JSON Web Token (JWT)** với Access Token (thời hạn ngắn, 60 phút) và Refresh Token được lưu an toàn trong CSDL để cấp lại phiên làm việc mà không bắt người dùng đăng nhập lại.
* **Phân quyền hạt mịn (Permission-based Authorization)**:
  * Không chỉ dừng lại ở Role (`Admin`, `Customer`), hệ thống định nghĩa danh sách Permissions rõ ràng:
    `Permissions.Orders.View`, `Permissions.Orders.Manage`, `Permissions.Catalog.Create`, `Permissions.Users.ManageRole`,...
  * Các Endpoint được bảo vệ bằng `.RequireAuthorization(Permissions.XYZ)`, đảm bảo nhân viên chăm sóc khách hàng không thể tự ý sửa giá sản phẩm, và nhân viên kho không thể can thiệp vai trò tài khoản.

### 3.4. Tích hợp Thanh toán Tự động VietQR / SePay & Webhook Idempotency
* **Tạo mã thanh toán VietQR động**:
  * Tích hợp cổng SePay Sacombank tạo mã QR có gắn mã đơn hàng (`OrderCode`) trong nội dung chuyển khoản.
* **Xử lý Webhook Idempotency (Chống trùng giao dịch)**:
  * Ngân hàng có thể gửi Webhook nhiều lần do retry mạng. Endpoint `api/v1/payment/webhook` kiểm tra trạng thái đơn hàng hiện tại (`PaymentStatus == Paid` hoặc `IsPaymentProcessed`).
  * Nếu giao dịch đã được xử lý, endpoint trả về `200 OK` ngay lập tức mà không thực hiện lại các logic phát sinh đơn hay trừ kho lần hai.

### 3.5. Background Processing & Hosted Services
Dự án triển khai các `IHostedService` / `BackgroundService` chạy nền:
1. **`TempImageCleanupService`**: Định kỳ quét thư mục `wwwroot/uploads/temp`, tự động dọn dẹp các tệp hình ảnh tạm thời được upload lên nhưng người dùng hủy không lưu sản phẩm/bài viết, chống tràn ổ cứng máy chủ.
2. **`ExpireAwaitingPaymentOrders`**: Quét các đơn hàng thanh toán chuyển khoản quá hạn (sau 15-30 phút không nhận được tiền), tự động hủy đơn và hoàn trả số lượng tồn kho đã giữ (Unreserve Stock).
3. **RFM Segmentation Worker**: Tự động tổng hợp chỉ số Recency, Frequency, Monetary để phân loại khách hàng (VIP, At Risk, Lost, New) định kỳ.

### 3.6. Global Error Handling theo Chuẩn RFC 7807 (ProblemDetails)
* Triển khai `IExceptionHandler` (`GlobalExceptionHandler.cs`) chặn toàn bộ lỗi phát sinh trong hệ thống.
* Chuẩn hóa cấu trúc phản hồi lỗi:
  * Lỗi Validation (FluentValidation) -> Trả về HTTP 400 kèm chi tiết lỗi từng trường.
  * Lỗi Không tìm thấy -> Trả về HTTP 404.
  * Lỗi Trùng lặp / Vi phạm nghiệp vụ -> Trả về HTTP 409 hoặc 422.
  * Lỗi Hệ thống ngoài mong muốn -> Log lỗi và trả về HTTP 500 kèm mã TraceId để truy vết mà không làm lộ thông tin nhạy cảm của server.

---

## 4. Sơ đồ Cấu trúc Thư mục Solution

```text
ECommerce_BE/
├── docs/                               # Thư mục tài liệu kỹ thuật & kiến trúc
│   ├── architecture/                   # Tài liệu kiến trúc, Database, Tech stack
│   ├── api/                            # Danh mục chi tiết các Endpoints & Specs
│   └── diagrams/                       # 10 Sơ đồ luồng HTML tương tác trực quan
├── ECommerce_API/                      # Web API Host Project (.NET 8/9)
│   ├── Common/                         # Tiện ích dùng chung
│   │   ├── Abstractions/               # IEndpoint, IApplicationDbContext
│   │   ├── Extensions/                 # EndpointExtensions, ServiceCollectionExtensions
│   │   ├── Models/                     # ApiResponse<T>, PaginatedList<T>
│   │   └── Security/                   # Permissions, Policy Constants
│   ├── Infrastructure/                 # Cấu hình hạ tầng
│   │   ├── Auth/                       # JWT Generator, Token Validators
│   │   ├── Identity/                   # IdentityDbContext, User & Role entities
│   │   └── Services/                   # EmailService, ImageStorageService
│   ├── Middleware/                     # GlobalExceptionHandler, ProblemDetails
│   └── Modules/                        # CÁC PHÂN HỆ MODULAR MONOLITH
│       ├── CRM/                        # Phân hệ Quản trị Quan hệ Khách hàng
│       │   ├── Contracts/              # ICrmDbContext, ICrmModule
│       │   ├── Domain/                 # Customer, SupportTicket, RfmScore, LoyaltyLedger
│       │   ├── EventHandlers/          # Lắng nghe sự kiện từ Storefront
│       │   ├── Features/               # Slices: Tickets, Loyalty, RFM, Customer360, Notes
│       │   ├── Persistence/            # CrmDbContext, EF Core Configurations
│       │   ├── Services/               # CRM Business Services
│       │   └── Workers/                # Background Jobs CRM
│       └── Storefront/                 # Phân hệ Thương mại Bán lẻ
│           ├── Catalog/                # Danh mục, Thương hiệu, Sản phẩm, SKUs đa cấp
│           ├── Identity/               # Quản lý User, Phân quyền RBAC, Profile
│           ├── Inventory/              # Quản lý tồn kho, Stock Reservation, Khóa lạc quan
│           ├── Marketing/              # Khuyến mãi, Coupon, Mã giảm giá, Đánh giá Reviews
│           ├── Ordering/               # Giỏ hàng, Gộp giỏ, Đặt hàng Checkout, Đơn hàng, Vận chuyển
│           ├── Payments/               # Cổng thanh toán VietQR / SePay, Webhooks
│           └── Persistence/            # StorefrontDbContext, Migrations
├── PLAN.md                             # Lộ trình hoàn thiện & Bảng kiểm toán hệ thống
└── README.md                           # Hướng dẫn khởi chạy mã nguồn cục bộ
```

