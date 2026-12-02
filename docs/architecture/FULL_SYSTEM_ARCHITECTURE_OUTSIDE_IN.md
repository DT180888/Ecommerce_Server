# BÁO CÁO THIẾT KẾ KIẾN TRÚC HỆ THỐNG E-COMMERCE & CRM
## (OUTSIDE-IN ARCHITECTURE SPECIFICATION & TECHNICAL BLUEPRINT)

> **Dự án**: Nền tảng Thương mại Điện tử Đa kênh & Hệ Quản trị Quan hệ Khách hàng (Headless E-Commerce & CRM System)  
> **Đơn vị / Nhóm phát triển**: HUTECH DACS Engineering Team  
> **Nền tảng công nghệ**: .NET 8/9 C# (Backend) & React / Next.js / Vite Monorepo (Frontend)  
> **Phương pháp tiếp cận**: Thiết kế Từ ngoài vào trong (Outside-In / C4 Model Approach)

---

## 📑 MỤC LỤC TỔNG QUAN

1. [Giới thiệu & Phương pháp luận "Từ Ngoài Vào Trong"](#1-giới-thiệu--phương-pháp-luận-từ-ngoài-vào-trong)
2. [TẦNG 1: Bối cảnh Thế giới Thực (System Context Layer)](#2-tầng-1-bối-cảnh-thế-giới-thực-system-context-layer)
   - 2.1. Đối tượng tương tác (Actors & Stakeholders)
   - 2.2. Dịch vụ bên thứ ba (External Integrations)
   - 2.3. Sơ đồ Ngữ cảnh Hệ thống (C4 Context Diagram)
3. [TẦNG 2: Bố trí Container & Kiến trúc Monorepo (Container Layer)](#3-tầng-2-bố-trí-container--kiến-trúc-monorepo-container-layer)
   - 3.1. Phân bổ các Container ứng dụng
   - 3.2. Giao thức giao tiếp & Ranh giới bảo mật
   - 3.3. Sơ đồ Container Kiến trúc (C4 Container Diagram)
4. [TẦNG 3: Bức tranh Phân hệ Backend (Modular Monolith & Bounded Contexts)](#4-tầng-3-bức-tranh-phân-hệ-backend-modular-monolith--bounded-contexts)
   - 4.1. Tại sao chọn Modular Monolith thay vì Microservices hay Monolith truyền thống?
   - 4.2. Hai Đại Phân hệ (Macro-Modules) & Các Bounded Contexts
   - 4.3. Cơ chế giao tiếp liên module bằng In-Process Domain Events (MediatR)
   - 4.4. Mô hình Tách biệt Dữ liệu (Dual DbContext Pattern)
5. [TẦNG 4: Mổ xẻ Chi tiết Một Lát cắt Tính năng (Vertical Slice & REPR Pattern)](#5-tầng-4-mổ-xẻ-chi-tiết-một-lát-cắt-tính-năng-vertical-slice--repr-pattern)
   - 5.1. Nỗi đau của Kiến trúc 3 Lớp truyền thống (Layered / Clean Architecture)
   - 5.2. Triết lý Vertical Slice & REPR (Request - Endpoint - Process - Response)
   - 5.3. Case Study: Phân tích Lát cắt "Tạo Đơn Hàng từ Giỏ" (`CreateOrderFromCart.cs`)
   - 5.4. Minimal APIs vs. Controllers: Tối ưu hiệu năng và Dependency Injection
6. [TẦNG 5: Các Cơ chế Kỹ thuật Chuyên sâu Dưới đáy (Deep Core Mechanics)](#6-tầng-5-các-cơ-chế-kỹ-thuật-chuyên-sâu-dưới-đáy-deep-core-mechanics)
   - 6.1. Bài toán Race Condition & Giữ kho 2 giai đoạn (Two-Phase Stock Reservation)
   - 6.2. Cơ chế Webhook Idempotency (Chống trùng lặp giao dịch ngân hàng VietQR)
   - 6.3. Phân quyền Hạt mịn theo Quyền hạn (Fine-grained Permission-based RBAC)
   - 6.4. Xử lý Tác vụ Chạy ngầm (Background Hosted Services)
   - 6.5. Quản lý Lỗi tập trung theo Chuẩn RFC 7807 (ProblemDetails)
7. [BẢNG TRA CỨU: Danh mục 189 API Endpoints theo Phân hệ](#7-bảng-tra-cứu-danh-mục-189-api-endpoints-theo-phân-hệ)
8. [Kết luận & Định hướng Mở rộng](#8-kết-luận--định-hướng-mở-rộng)

---

## 1. Giới thiệu & Phương pháp luận "Từ Ngoài Vào Trong"

Khi xây dựng hoặc đánh giá một hệ thống phần mềm cấp doanh nghiệp, sai lầm phổ biến nhất là đi thẳng vào chi tiết vụn vặt (code class, bảng cơ sở dữ liệu) mà không hiểu rõ bức tranh toàn cảnh.

Phương pháp luận **Từ ngoài vào trong (Outside-In)** lấy cảm hứng từ mô hình **C4 Model** (Simon Brown), chia hệ thống thành 5 mức độ phóng đại (zoom levels):
* **Cấp độ 1 (Vệ tinh)**: Nhìn hệ thống như một "hộp đen" đặt trong môi trường kinh doanh và người dùng thực tế.
* **Cấp độ 2 (Container)**: Nhìn vào các ứng dụng lớn tương tác với nhau (Frontend, Backend, Database).
* **Cấp độ 3 (Module)**: Mở nắp Backend ra để xem các khối nghiệp vụ lớn (Bounded Contexts) được chia tách như thế nào.
* **Cấp độ 4 (Tính năng)**: Mổ xẻ cách 1 tính năng nghiệp vụ cụ thể được xử lý (từ Request của người dùng đến Response trả về).
* **Cấp độ 5 (Cơ chế lõi)**: Soi kính hiển vi vào các giải pháp kỹ thuật phức tạp nhất (Khóa dữ liệu, Chống bán quá tồn, Idempotency, Phân quyền hạt mịn).

---

## 2. TẦNG 1: Bối cảnh Thế giới Thực (System Context Layer)

Ở tầng ngoài cùng, hệ thống đóng vai trò là một **Nền tảng Thương mại Điện tử và Quản trị Khách hàng khép kín**, phục vụ 2 nhóm người dùng chính và tích hợp với 3 hạ tầng bên ngoài.

### 2.1. Đối tượng tương tác (Actors & Stakeholders)
1. **Khách hàng Mua sắm (End-Customer)**:
   - Duyệt xem danh mục sản phẩm, tìm kiếm theo bộ lọc đa chiều (thương hiệu, khoảng giá, thuộc tính màu/size).
   - Quản lý giỏ hàng (khách vãng lai chưa đăng nhập hoặc thành viên).
   - Đặt hàng và thực hiện thanh toán tự động qua mã VietQR động.
   - Theo dõi trạng thái đơn hàng và lịch sử giao hàng.
   - Gửi yêu cầu hỗ trợ (Support Ticket) và khiếu nại đổi trả (RMA).
   - Tích lũy điểm thưởng thành viên (Loyalty Points) và đổi mã giảm giá.
2. **Nhân viên & Quản trị viên (CRM & Store Operators)**:
   - *Nhân viên CSKH*: Tiếp nhận và xử lý Ticket, trao đổi tin nhắn trực tiếp với khách hàng, ghi chú nội bộ (Customer Notes).
   - *Nhân viên Kho*: Quản lý danh mục sản phẩm, cập nhật tồn kho đa biến thể SKU, theo dõi cảnh báo hết hàng.
   - *Nhân viên Marketing*: Thiết lập chiến dịch khuyến mãi (Promotion), phát hành mã Voucher, gửi email kích cầu giỏ hàng bỏ quên.
   - *Ban Quản trị (Admin)*: Xem bảng điều khiển KPIs doanh thu, xuất báo cáo tài chính, phân quyền vai trò tài khoản (RBAC).

### 2.2. Dịch vụ bên thứ ba (External Integrations)
1. **Cổng thanh toán SePay (Sacombank VietQR)**: Cung cấp giải pháp nhận thông báo biến động số dư tài khoản ngân hàng qua Webhook (IPN - Instant Payment Notification) thời gian thực.
2. **Hệ thống Máy chủ Email (SMTP Server)**: Chịu trách nhiệm gửi email hóa đơn giao dịch, email xác nhận đổi mật khẩu và email tự động tiếp thị lại.
3. **Lưu trữ Tệp tin (File Storage - Local / Cloudinary)**: Quản lý hình ảnh sản phẩm, hình ảnh chứng từ và ảnh phản hồi khiếu nại của khách hàng.

---

## 3. TẦNG 2: Bố trí Container & Kiến trúc Monorepo (Container Layer)

Hệ thống được thiết kế theo mô hình **Headless Architecture**, phân tách rạch ròi giữa giao diện người dùng (Presentation Layer) và máy chủ nghiệp vụ (Business API Layer).

### 3.1. Phân bổ các Container ứng dụng

| Container | Công nghệ & Nền tảng | Cổng / Môi trường | Nhiệm vụ chính |
| :--- | :--- | :--- | :--- |
| **`ecommerce-client`** | Next.js / React, Tailwind CSS | `http://localhost:5173` | Giao diện cửa hàng trực tuyến dành riêng cho khách hàng mua sắm, tối ưu hóa trải nghiệm di động và SEO. |
| **`crm-admin`** | React, Ant Design, Vite | `http://localhost:5174` | Cổng thông tin nội bộ dành riêng cho đội ngũ vận hành, hỗ trợ khách hàng và ban lãnh đạo. |
| **`ECommerce_API`** | ASP.NET Core Web API (.NET 8/9) | `https://localhost:7000` | Máy chủ xử lý toàn bộ logic nghiệp vụ, bảo mật, xác thực và tích hợp cơ sở dữ liệu. |
| **`Cơ sở dữ liệu`** | Microsoft SQL Server | Port `1433` | Lưu trữ dữ liệu quan hệ, đảm bảo tính toàn vẹn ACID, lưu trữ transaction logs và concurrency tokens. |

### 3.2. Giao thức giao tiếp & Ranh giới bảo mật
* **Client ➔ API**: Sử dụng chuẩn **RESTful HTTP/HTTPS**, dữ liệu đóng gói dạng `JSON`.
* **Xác thực phiên**: Toàn bộ yêu cầu bảo mật gửi kèm Header `Authorization: Bearer <JWT_ACCESS_TOKEN>`.
* **Cơ chế CORS**: Cấu hình `FrontendPolicy` chỉ cho phép đúng tên miền/cổng của Client và CRM Admin được gửi request và cookie xác thực.

---

## 4. TẦNG 3: Bức tranh Phân hệ Backend (Modular Monolith & Bounded Contexts)

### 4.1. Tại sao chọn Modular Monolith thay vì Microservices hay Monolith truyền thống?

Đây là quyết định kiến trúc quan trọng nhất của toàn bộ hệ thống:

```
[ Traditional Monolith ]              [ Modular Monolith ]              [ Microservices ]
(Dính chùm - Spaghetti)              (Độc lập logic trong 1 khối)       (Phân tán vật lý)
    Code rối rắm                         Code chia Bounded Contexts        Phức tạp hạ tầng
    Sửa 1 chỗ hỏng cả app               Giao tiếp bằng Domain Event       Trễ mạng & Data sync
    Deploy đơn giản                      Deploy 1 Container cực nhẹ        Quản không nổi
         ❌                                     ✅                                ❌
```

1. **So với Monolith truyền thống**: Tránh được căn bệnh "Big Ball of Mud". Code trong từng phân hệ được cô lập ranh giới (Bounded Context). Không một phân hệ nào được phép tự do truy cập trực tiếp vào bảng cơ sở dữ liệu của phân hệ khác.
2. **So với Microservices**: Tránh được độ trễ mạng (Network Latency), không phải đối mặt với bài toán Giao dịch phân tán (Distributed Transaction / 2PC / Saga), không tốn chi phí vận hành cụm Kubernetes phức tạp. Khi hệ thống lớn mạnh, bất kỳ module nào cũng có thể tách thành Microservice độc lập chỉ trong vài ngày.

### 4.2. Hai Đại Phân hệ (Macro-Modules) & 10 Bounded Contexts

Toàn bộ Backend được cấu trúc thành 2 Macro-Modules:

#### A. Phân hệ Thương mại (Storefront Macro-Module)
1. **Identity & Auth**: Đăng ký, đăng nhập, cấp phát JWT, xác thực email, quản lý Roles và Permissions.
2. **Catalog Context**: Quản lý cây danh mục sản phẩm đa cấp, thương hiệu, bộ sưu tập, thuộc tính linh động (Color, Size, Material), sản phẩm và biến thể SKU.
3. **Inventory Context**: Quản lý tồn kho theo từng SKU, cơ chế giữ hàng tạm thời (Stock Reservation), khóa lạc quan chống Race Condition.
4. **Ordering Context**: Giỏ hàng (Cart), logic gộp giỏ hàng vãng lai vào tài khoản thành viên, quy trình Đặt hàng (Checkout) và theo dõi trạng thái đơn hàng.
5. **Payments Context**: Tạo liên kết thanh toán, sinh mã VietQR động, tiếp nhận và xác thực Webhook SePay.
6. **Marketing Context**: Quản lý chương trình khuyến mãi (Promotion), phát hành Voucher giảm giá và kiểm duyệt đánh giá sản phẩm (Reviews).

#### B. Phân hệ Quản trị Quan hệ Khách hàng (CRM Macro-Module)
1. **Customer 360**: Tổng hợp toàn cảnh hồ sơ khách hàng: hành vi mua sắm, giá trị trọn đời (LTV), các ghi chú nội bộ (Staff Notes) và nhãn định danh (Tags).
2. **Support Tickets & RMA**: Tiếp nhận sự cố, quản lý vòng đời ticket hỗ trợ, luồng tin nhắn trao đổi đa chiều, quy trình đổi trả hàng (RMA).
3. **Loyalty & Points Engine**: Quản lý sổ cái điểm thưởng (LoyaltyPointLedger), cơ cấu nâng hạng thẻ hội viên (Bronze, Silver, Gold, Platinum).
4. **RFM Segmentation Engine**: Thuật toán tự động chấm điểm Recency (Gần đây), Frequency (Tần suất), Monetary (Số tiền) để xếp khách hàng vào các nhóm chiến lược.
5. **Abandoned Cart Recovery**: Nhận diện giỏ hàng bị bỏ quên sau thời gian quy định và kích hoạt kịch bản email cứu giỏ hàng.

### 4.3. Cơ chế giao tiếp liên module bằng In-Process Domain Events (MediatR)

Để các module không bị "nối cứng" (tight-coupling) vào nhau, hệ thống áp dụng nguyên lý **Event-Driven trong cùng tiến trình**:

* **Quy trình hoạt động**:
  1. Khi người dùng hoàn tất đặt hàng, phân hệ `Ordering` phát đi thông báo: `await mediator.Publish(new OrderPlacedEvent(orderId), ct);`.
  2. Phân hệ `Ordering` kết thúc nhiệm vụ của mình mà không cần quan tâm các bên khác làm gì tiếp theo.
  3. Phân hệ `CRM` có một lớp `CrmOrderPlacedEventHandler` cài đặt `INotificationHandler<OrderPlacedEvent>` để tự động cập nhật doanh số khách hàng.
  4. Phân hệ `Loyalty` có một lớp `LoyaltyOrderPlacedEventHandler` để tính điểm thưởng.
  5. Phân hệ `Email` có một lớp `SendOrderInvoiceEmailHandler` để gửi thư hóa đơn.
* **Lợi ích**: Nếu ngày mai tắt bỏ tính năng Tích điểm Loyalty, phân hệ Đặt hàng hoàn toàn không bị ảnh hưởng và không cần sửa một dòng code nào.

### 4.4. Mô hình Tách biệt Dữ liệu (Dual DbContext Pattern)

Hệ thống triển khai 2 `DbContext` độc lập:
* **`StorefrontDbContext`**: Quản lý các bảng: `Products`, `ProductSkus`, `Categories`, `Orders`, `OrderItems`, `Inventories`, `Coupons`, `AspNetUsers`.
* **`CrmDbContext`**: Quản lý các bảng: `Customers`, `SupportTickets`, `TicketMessages`, `CustomerNotes`, `CustomerTags`, `LoyaltyPointLedgers`, `CustomerRfmScores`, `AutomationTriggers`.

* **Tại sao không gộp làm 1 DbContext?**:
  * Tránh hiện tượng **"God Entity"**: Trong Storefront, một tài khoản chỉ cần tên, email, mật khẩu và địa chỉ nhận hàng. Nhưng trong CRM, đối tượng khách hàng đó lại cần lưu: điểm RFM, phân hạng VIP, tổng chi tiêu, lịch sử phàn nàn. Nếu gộp chung, bảng `User` sẽ phình to khủng khiếp. Tách biệt DbContext giúp mô hình dữ liệu của từng phân hệ giữ được tính tinh gọn và chính xác.

---

## 5. TẦNG 4: Mổ xẻ Chi tiết Một Lát cắt Tính năng (Vertical Slice & REPR Pattern)

### 5.1. Nỗi đau của Kiến trúc 3 Lớp truyền thống (Layered Architecture)

Trong kiến trúc 3 lớp (Controllers ➔ Services ➔ Repositories ➔ Entities), tính năng bị xé vụn theo chiều ngang. Mỗi khi cần thêm một trường dữ liệu (ví dụ: `Ghi chú giao hàng`):
* Phải sửa `OrderController.cs` (Presentation)
* Phải sửa `IOrderService.cs` và `OrderService.cs` (Business Logic)
* Phải sửa `IOrderRepository.cs` và `OrderRepository.cs` (Data Access)
* Phải sửa `OrderDto.cs` và `OrderEntity.cs` (Domain)

Hậu quả là **Shotgun Surgery** (sửa 1 tính năng phải mổ xẻ 5-6 file ở 4 thư mục khác nhau), tăng nguy cơ xung đột code (merge conflict) khi làm việc nhóm.

### 5.2. Triết lý Vertical Slice & REPR Pattern

Dự án áp dụng **Vertical Slice Architecture** theo chuẩn **REPR** (Request - Endpoint - Process - Response). Toàn bộ mã nguồn phục vụ một tính năng được gói gọn trong **một lát cắt duy nhất**:

```text
Modules/Storefront/Ordering/Features/Orders/CreateOrderFromCart.cs
│
├── 1. Request DTO        : Nhận dữ liệu đầu vào từ HTTP POST (Địa chỉ, Voucher, Phương thức)
├── 2. Validator          : FluentValidation kiểm tra ràng buộc nghiệp vụ đầu vào
├── 3. Command Definition : MediatR IRequest<ApiResponse<OrderResponse>>
├── 4. Business Handler   : Logic nghiệp vụ cốt lõi (Tính giá, Khóa kho, Lưu đơn, Bắn Event)
├── 5. Response DTO       : Cấu trúc JSON trả về cho Frontend
└── 6. Minimal Endpoint   : Đăng ký URL Route và phân quyền bảo vệ
```

### 5.3. Case Study: Phân tích Lát cắt "Tạo Đơn Hàng từ Giỏ" (`CreateOrderFromCart.cs`)

Vòng đời xử lý của một yêu cầu đặt hàng đi qua 6 trạm kiểm soát nghiêm ngặt:
1. **Trạm 1 (Endpoint Mapping)**: Endpoint tiếp nhận request tại `POST /api/v1/orders/checkout`, kiểm tra xác thực JWT thông qua `.RequireAuthorization()`.
2. **Trạm 2 (Input Validation)**: `CreateOrderValidator` kiểm tra dữ liệu đầu vào: Số điện thoại phải đúng định dạng, Họ tên không được để trống, Địa chỉ giao hàng hợp lệ.
3. **Trạm 3 (MediatR Dispatcher)**: Request được đóng gói thành `CreateOrderCommand` và chuyển giao vào pipeline của MediatR.
4. **Trạm 4 (Execution & Database Transaction)**:
   - Handler mở một Database Transaction (`BeginTransactionAsync`).
   - Đọc thông tin giỏ hàng của người dùng kèm chi tiết các biến thể SKU.
   - Gọi phân hệ Kho để thực hiện **Giữ kho tạm thời (Stock Reservation)**.
   - Nếu áp dụng mã giảm giá, kiểm tra điều kiện áp dụng và khấu trừ số tiền hợp lệ.
   - Lưu hóa đơn vào bảng `Orders` và các dòng chi tiết vào bảng `OrderItems`.
   - Lưu vết snapshot giá bán và tên sản phẩm tại thời điểm mua (`UnitPriceAtPurchase`) để đảm bảo biến động giá tương lai không làm sai lệch hóa đơn quá khứ.
   - Xóa sạch giỏ hàng hiện tại của khách hàng.
   - Commit Database Transaction.
5. **Trạm 5 (Event Broadcasting)**: Phát tán `OrderPlacedEvent` đến các phân hệ vệ tinh (CRM, Email, Loyalty).
6. **Trạm 6 (Standard Response)**: Đóng gói kết quả vào đối tượng `ApiResponse<OrderResponse>.Success(order)` và trả về mã HTTP `200 OK`.

### 5.4. Minimal APIs vs. Controllers: Tối ưu hiệu năng và Dependency Injection

Dự án loại bỏ hoàn toàn các Controller cồng kềnh truyền thống và chuyển sang **Minimal APIs**:
* **Không tốn tài nguyên Reflection**: Giảm 20% thời gian trễ và tiết kiệm bộ nhớ RAM của Server trong các bài đo tải cao.
* **Dependency Injection chuẩn xác**: Mỗi handler chỉ inject đúng những service mình thực sự sử dụng, không bị tình trạng Constructor Controller dài dằng dặc inject thừa thãi.
* **Tự động quét và đăng ký (Auto-Scanning)**: Nhờ Interface `IEndpoint` và Extension method `builder.Services.AddEndpoints()`, lập trình viên chỉ cần tạo file tính năng mới, hệ thống sẽ tự động quét và mở Route mà không cần khai báo thủ công tại `Program.cs`.

---

## 6. TẦNG 5: Các Cơ chế Kỹ thuật Chuyên sâu Dưới đáy (Deep Core Mechanics)

### 6.1. Bài toán Race Condition & Giữ kho 2 giai đoạn (Two-Phase Stock Reservation)

Một trong những bài toán phức tạp nhất của hệ thống bán hàng là **tránh bán quá tồn (Overselling)** khi có nhiều khách hàng cùng lúc bấm mua một món hàng cuối cùng trong kho.

Hệ thống giải quyết triệt để vấn đề này qua mô hình **Giữ kho 2 giai đoạn**:
1. **Giai đoạn 1: Giữ kho tạm (Reserve)**:
   - Khi khách hàng nhấn Đặt hàng, hệ thống không trừ trực tiếp vào tồn thực tế (`TotalStock`) mà trừ vào số lượng khả dụng (`AvailableStock`) và tăng số lượng giữ chỗ (`ReservedStock`).
   - Sử dụng **Khóa lạc quan (Optimistic Concurrency Control)** thông qua trường `RowVersion` / Concurrency Token trong Entity Framework Core.
   - Nếu hai luồng giao dịch cùng cố gắng giữ chiếc áo cuối cùng, giao dịch đến sau sẽ bị bắn ra ngoại lệ `DbUpdateConcurrencyException` và bị từ chối an toàn với thông báo: *"Sản phẩm vừa hết hàng"*.
2. **Giai đoạn 2: Khấu trừ vĩnh viễn (Commit)**:
   - Khi khách hàng quét mã VietQR và hệ thống nhận được Webhook thanh toán thành công, số lượng giữ chỗ (`ReservedStock`) mới chính thức được trừ khỏi tồn thực (`TotalStock`).
3. **Giai đoạn 3: Tự động hoàn trả kho (Rollback)**:
   - Nếu sau 15 phút khách hàng không thanh toán, một Background Worker (`ExpireAwaitingPaymentOrders`) sẽ tự động hủy đơn và hoàn trả lại số lượng khả dụng cho sản phẩm để người khác tiếp tục mua.

### 6.2. Cơ chế Webhook Idempotency (Chống trùng lặp giao dịch ngân hàng VietQR)

Khi tích hợp Webhook với bên thứ ba (ngân hàng hoặc cổng SePay), lỗi mạng chập chờn có thể khiến cổng thanh toán gửi lại (retry) một thông báo thanh toán thành công nhiều lần.
* **Nguy cơ nếu không xử lý**: Hệ thống có thể trừ kho 2 lần, cộng điểm thưởng 2 lần hoặc gửi 2 email cho một đơn hàng.
* **Giải pháp của hệ thống (Idempotency Pattern)**:
  - Khi Webhook gửi đến tại `POST /api/v1/payment/webhook`, hệ thống trích xuất mã đơn hàng (`orderId`).
  - Hệ thống kiểm tra trạng thái thanh toán hiện tại của đơn hàng trong Database:
    - Nếu `Order.PaymentStatus == PaymentStatus.Paid`, hệ thống hiểu rằng giao dịch này đã được ghi nhận trước đó.
    - Ngay lập tức trả về mã HTTP `200 OK` cho SePay để xác nhận đã nhận tin, nhưng **ngắt toàn bộ logic xử lý phía sau**, đảm bảo dữ liệu không bao giờ bị nhân đôi.

### 6.3. Phân quyền Hạt mịn theo Quyền hạn (Fine-grained Permission-based RBAC)

Thay vì chỉ phân quyền cứng theo vai trò (`[Authorize(Roles = "Admin")]`), hệ thống áp dụng cơ chế phân quyền theo từng hành động cụ thể (**Permissions**):
* Hệ thống định nghĩa bảng mã quyền chi tiết:
  - `Permissions.Orders.View`: Chỉ được xem danh sách đơn hàng.
  - `Permissions.Orders.Manage`: Được phép duyệt đơn, đổi trạng thái vận chuyển.
  - `Permissions.Catalog.Create`: Được phép tạo sản phẩm mới.
  - `Permissions.Security.ManageRoles`: Quyền tối cao phân quyền cho nhân viên khác.
* Mỗi Role (`Admin`, `SalesStaff`, `SupportStaff`, `WarehouseStaff`) được cấp một tập hợp các Claims quyền hạn cụ thể.
* Các API Endpoint được bảo vệ bằng `.RequireAuthorization(Permissions.Orders.Manage)`, giúp linh hoạt tạo ra các vai trò mới mà không cần biên dịch lại code Backend.

### 6.4. Xử lý Tác vụ Chạy ngầm (Background Hosted Services)

Hệ thống triển khai các dịch vụ nền kế thừa `BackgroundService` để vận hành trơn tru:
1. **`TempImageCleanupService`**: Định kỳ quét thư mục lưu trữ ảnh tạm (`wwwroot/uploads/temp`). Nếu người dùng tải ảnh lên nhưng sau đó hủy form và không lưu sản phẩm, các tệp ảnh mồ côi này sẽ tự động bị xóa sau 24 giờ để tránh cạn kiệt dung lượng ổ cứng máy chủ.
2. **`ExpireAwaitingPaymentOrders`**: Quét định kỳ mỗi 5 phút để tìm kiếm các đơn hàng ở trạng thái chờ thanh toán chuyển khoản quá thời gian quy định, tự động chuyển đơn sang `Cancelled` và giải phóng kho hàng.
3. **`RfmCalculationWorker`**: Định kỳ tính toán và cập nhật lại điểm phân khúc khách hàng (Recency, Frequency, Monetary) để phản ánh tức thời nhóm khách hàng VIP và khách hàng có nguy cơ rời bỏ.

### 6.5. Quản lý Lỗi tập trung theo Chuẩn RFC 7807 (ProblemDetails)

Dự án tuyệt đối không sử dụng các khối `try-catch` bừa bãi trong các tầng nghiệp vụ:
* Triển khai `GlobalExceptionHandler` kế thừa chuẩn `IExceptionHandler` của .NET 8/9.
* Khi có bất kỳ ngoại lệ nào xảy ra:
  - Nếu là lỗi `ValidationException` do dữ liệu không hợp lệ: Trả về HTTP `400 Bad Request` kèm danh sách chi tiết các trường bị lỗi.
  - Nếu là lỗi `KeyNotFoundException`: Trả về HTTP `404 Not Found`.
  - Nếu là lỗi vi phạm nghiệp vụ (`InvalidOperationException`): Trả về HTTP `422 Unprocessable Entity`.
  - Nếu là lỗi sập hệ thống không mong muốn: Ghi log chi tiết vào hệ thống giám sát và trả về HTTP `500 Internal Server Error` kèm mã `TraceId` để phục vụ điều tra mà không để lộ chuỗi Callstack nhạy cảm ra ngoài môi trường Internet.

---

## 7. BẢNG TRA CỨU: Danh mục 189 API Endpoints theo Phân hệ

Hệ thống cung cấp tổng cộng 189 API Endpoints được chuẩn hóa tiền tố `api/v1/`:

| Phân hệ nghiệp vụ | Số lượng API | Các nhóm chức năng chính | Vai trò truy cập chính |
| :--- | :---: | :--- | :--- |
| **Identity & Authentication** | 12 | Đăng ký, Đăng nhập, Làm mới Token (Refresh), Đổi/Quên mật khẩu, Profile cá nhân, Quản lý Roles & Permissions. | Khách hàng & Quản trị viên |
| **Catalog (Sản phẩm & Danh mục)** | 48 | Cây danh mục (Category Tree), Thuộc tính (Attributes), Thương hiệu (Brands), Bộ sưu tập (Collections), Sản phẩm & Biến thể SKU đa cấp. | Public & Quản trị kho |
| **Ordering & Giỏ hàng** | 22 | Giỏ hàng cá nhân, Gộp giỏ vãng lai (Cart Merge), Dự toán đơn (Checkout Preview), Tạo đơn hàng, Cập nhật trạng thái đơn, Quản lý vận chuyển (Shipments). | Khách hàng & Nhân viên bán hàng |
| **Payments (Thanh toán)** | 6 | Tạo URL thanh toán VietQR động, Webhook tiếp nhận thanh toán SePay, Callback xác thực giao dịch ngân hàng. | Public & Webhook Gateway |
| **Marketing & Đánh giá** | 18 | Chiến dịch khuyến mãi (Promotions), Phát hành mã Voucher/Coupon cá nhân, Thu thập mã giảm giá, Viết và duyệt đánh giá sản phẩm (Reviews). | Khách hàng & Nhân viên Marketing |
| **Inventory (Kho bãi)** | 8 | Tra cứu kho theo SKU, Cập nhật tồn kho, Giữ kho tạm thời (Stock Reservation), Cập nhật hàng loạt (Bulk SKUs update). | Quản trị kho |
| **CRM - Customer 360 & Tags** | 14 | Xem hồ sơ khách hàng 360 độ, Ghi chú nội bộ CSKH (Customer Notes có tính năng ghim Pin), Gắn nhãn phân loại khách hàng (Tags). | Nhân viên CSKH & Admin |
| **CRM - Tickets & Hỗ trợ** | 12 | Tạo ticket khiếu nại, Trao đổi tin nhắn nội bộ/khách hàng, Cập nhật trạng thái xử lý ticket, Đính kèm đơn hàng đổi trả (RMA). | Khách hàng & Nhân viên CSKH |
| **CRM - Loyalty & Điểm thưởng** | 8 | Xem điểm tích lũy cá nhân, Tra cứu sổ cái lịch sử biến động điểm (Ledger), Cấu hình hạng thành viên (Tiers), Điều chỉnh điểm thủ công. | Khách hàng & Quản trị viên |
| **CRM - Phân khúc RFM & Tự động** | 10 | Chấm điểm phân khúc RFM, Xem danh sách khách hàng theo nhóm (VIP, At Risk), Xuất file phân khúc, Kích hoạt kịch bản tự động hóa (Triggers). | Quản trị viên & Marketing |
| **CRM - Giỏ hàng bỏ quên** | 4 | Thống kê danh sách giỏ hàng bị bỏ rơi (Abandoned Carts), Kích hoạt gửi email cứu giỏ hàng kèm ưu đãi. | Nhân viên Marketing |
| **Thống kê, Báo cáo & Tiện ích** | 27 | KPIs Dashboard, Biểu đồ doanh thu thời gian thực, Báo cáo doanh số theo Brand/Category, Tỷ suất ROI khuyến mãi, Export báo cáo, Upload ảnh. | Ban giám đốc & Quản trị viên |

---

## 8. Kết luận & Định hướng Mở rộng

Bản thiết kế kiến trúc của dự án được xây dựng dựa trên sự cân bằng tối ưu giữa **tính thực tiễn trong phát triển** và **khả năng mở rộng bền vững**:
1. **Dễ bảo trì**: Bất kỳ thành viên mới nào trong nhóm cũng có thể nhanh chóng định vị được file code cần sửa nhờ cấu trúc Vertical Slice rõ ràng.
2. **Hiệu năng cao**: Tận dụng tối đa sức mạnh của ASP.NET Core Minimal APIs và EF Core tối ưu hóa truy vấn `AsNoTracking()`.
3. **Độ tin cậy nghiệp vụ**: Khóa lạc quan chống bán quá tồn kho và Idempotency bảo vệ an toàn cho các giao dịch tài chính.
4. **Sẵn sàng chuyển đổi Microservices**: Khi quy mô người dùng tăng trưởng vượt bậc, các phân hệ độc lập (như CRM hoặc Payments) có thể tách thành dịch vụ microservice chạy riêng rẽ mà không cần viết lại mã nguồn cốt lõi.

