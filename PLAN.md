# 📋 KẾ HOẠCH PHÁT TRIỂN & THEO DÕI TIẾN ĐỘ HỆ THỐNG BACKEND E-COMMERCE

> **Tài liệu theo dõi tiến độ, đánh giá chất lượng và lộ trình hoàn thiện hệ thống Backend.**  
> *Cập nhật lần cuối: 23/09/2026*  
> *Mục tiêu: Đưa hệ thống từ mức Đồ án xuất sắc (85%) lên Sẵn sàng vận hành thực tế - Production Ready (100%).*

---

## 📊 1. Bảng Đánh Giá Hiện Trạng Hệ Thống (System Audit)

| Phân hệ (Module) | Hiện trạng | Tiến độ | Đánh giá & Rủi ro |
| :--- | :--- | :---: | :--- |
| **Kiến trúc & Hạ tầng** | Modular Monolith Mềm (6 Modules) + MediatR + EF Core 9 + Minimal APIs | `100%` | ✅ Chuẩn mực, đóng gói Bounded Contexts, dễ mở rộng & tái sử dụng. |
| **Tài khoản & Phân quyền (Identity)** | Identity + JWT Bearer + RBAC + IIdentityModule | `100%` | ✅ Đóng gói hoàn chỉnh trong Modules/Identity, bảo mật User Secrets. |
| **Quản lý Sản phẩm (Catalog)** | Danh mục cây, Brands, Collections, Multi-SKUs + ICatalogModule | `100%` | ✅ Thiết kế biến thể SKU chuẩn, snapshot contract độc lập. |
| **Khuyến mãi & Giảm giá (Marketing)** | Coupon/Promotion đa điều kiện + Reviews + IMarketingModule | `100%` | ✅ Đóng gói trong Modules/Marketing, chiết khấu chính xác. |
| **Tồn kho (Inventory)** | Giữ kho (Reservation) + Trừ kho (Commit) + Concurrency Token | `100%` | ✅ Đóng gói trong Modules/Inventory + IInventoryModule chống âm kho. |
| **Bán hàng & Đặt hàng (Ordering)** | Cart CRUD, Merge cart, Checkout, Shipments + IOrderingModule | `100%` | ✅ Đóng gói trong Modules/Ordering + In-Process Events. |
| **Thanh toán (Payments)** | SePay Sacombank VietQR + Webhook IPN + IPaymentModule | `100%` | ✅ Đóng gói trong Modules/Payments, phát tán PaymentSucceededEvent. |
| **Đánh giá & Phản hồi (Reviews)** | CRUD Reviews + Duyệt bình luận Admin | `100%` | ✅ Đã tích hợp trong Modules/Marketing. |
| **Email Giao dịch** | Template HTML hóa đơn + Gửi mail tự động khi đặt/trả tiền | `100%` | ✅ Hoàn thiện trong Infrastructure/Email. |
| **Vận chuyển (Logistics)** | Phí ship cố định (30,000đ) | `30%` | ⚠️ Chờ tích hợp tính cước động theo Tỉnh/Thành người nhận (Mục 3.2). |

**Tổng tiến độ hoàn thiện:** `~92%`

---

## 🎯 2. Lộ Trình Triển Khai Chi Tiết (Milestones & Roadmap)

---

### 🟢 Giai Đoạn 1: Hoàn Thiện Nghiệp Vụ Cốt Lõi Còn Thiếu (Core Business Features)
*Mục tiêu: Bổ sung các tính năng tương tác người dùng quan trọng để hoàn tất trải nghiệm mua sắm.*

- [x] **1.1. Module Đánh giá & Bình luận sản phẩm (Product Reviews & Ratings)** `[Ưu tiên: Cao]`
  - [x] `Features/Reviews/CreateProductReview.cs`: Khách hàng gửi đánh giá (1-5 sao, tiêu đề, nội dung).
    - [x] Nghiệp vụ: Chỉ cho phép người dùng đã mua sản phẩm (đơn hàng ở trạng thái `Completed` hoặc `Delivered`) được đánh giá.
    - [x] Mỗi đơn hàng/sản phẩm chỉ được đánh giá 1 lần để chống spam.
    - [x] Tùy chọn B: Mặc định `IsApproved = false`, chờ Admin duyệt.
  - [x] `Features/Reviews/ListProductReviews.cs`: Xem danh sách đánh giá theo sản phẩm.
    - [x] Hỗ trợ phân trang (`pageNumber`, `pageSize`) và lọc theo số sao.
    - [x] Trả về thống kê: Điểm trung bình (Average Rating), tổng số review, tỷ lệ từng mức sao (5★ - 1★).
  - [x] `Features/Reviews/Admin/AdminReviewManagement.cs`: Admin xem tất cả đánh giá, duyệt (`ToggleApprove`) hoặc xóa bình luận vi phạm.

- [x] **1.2. Module Email Giao Dịch Đơn Hàng (Order Transactional Emails)** `[Ưu tiên: Cao]`
  - [x] `Common/Interfaces/IEmailTemplateService.cs` & `EmailTemplateService.cs`: Thiết kế template HTML responsive chuyên nghiệp (hóa đơn, địa chỉ, bảng giá, cập nhật trạng thái).
  - [x] Tích hợp gửi email xác nhận đặt hàng tự động (`Order Confirmation Email`) sau khi tạo đơn thành công trong `CreateOrderFromCart.cs`.
  - [x] Tích hợp gửi email cập nhật khi đơn hàng chuyển sang trạng thái: Đang giao hàng (`Shipped`), Hoàn tất (`Completed`), hoặc Hủy đơn (`Cancelled`) trong `UpdateOrderStatus.cs`.

---

### 🟡 Giai Đoạn 2: Gia Cố Độ Tin Cậy & An Toàn Dữ Liệu (Reliability & Concurrency)
*Mục tiêu: Ngăn chặn lỗi thất thoát hàng hóa, âm kho và bảo mật thông tin cấu hình.*

- [x] **2.1. Xử lý tranh chấp kho hàng (Optimistic Concurrency Control)** `[Ưu tiên: Rất cao]`
  - [x] Bổ sung thuộc tính `[Timestamp] public byte[] RowVersion { get; set; }` vào [Inventory.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Domain/Entites/Inventory.cs).
  - [x] Cấu hình Fluent API trong [InventoryConfig.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Infrastructure/Configurations/InventoryConfig.cs): `b.Property(x => x.RowVersion).IsRowVersion();`.
  - [x] Tạo Migration cập nhật database: `AddInventoryRowVersion`.
  - [x] Bắt lỗi `DbUpdateConcurrencyException` trong [CreateOrderFromCart.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Features/Orders/CreateOrderFromCart.cs) và [PaymentCallback.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Features/Payments/PaymentCallback.cs) để chống âm kho.

- [x] **2.2. Chuẩn hóa Bảo mật Cấu hình Môi trường (Configuration Hardening)** `[Ưu tiên: Trung bình]`
  - [x] Tách mật khẩu ứng dụng Gmail, JWT Secret Key và Connection String ra khỏi [appsettings.json](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/appsettings.json).
  - [x] Thiết lập kho lưu trữ bảo mật `User Secrets` cho môi trường Development (`dotnet user-secrets`) và sẵn sàng cho `Environment Variables` trên Production.

---

### 🟣 Giai Đoạn 2.5: Tái Cấu Trúc Kiến Trúc Modular Monolith Mềm (Logical Modular Monolith)
*Mục tiêu: Đóng gói hệ thống thành 6 Bounded Contexts độc lập (Catalog, Ordering, Inventory, Payments, Identity, Marketing) trong cùng 1 project, chuẩn hóa Contracts và Events để sẵn sàng tái sử dụng cao.*

- [x] **2.5.1. Module Payments (Cổng thanh toán & Webhook)** `[Ưu tiên: Cao]`
  - [x] Tổ chức thư mục `Modules/Payments` (Features, Gateways, Contracts).
  - [x] Định nghĩa `IPaymentModule` công khai cho Ordering sử dụng.
  - [x] Đóng gói SePayGateway, MockPaymentGateway, Webhook và Callbacks.

- [x] **2.5.2. Module Identity (Người dùng, Xác thực & Phân quyền)** `[Ưu tiên: Cao]`
  - [x] Tổ chức thư mục `Modules/Identity` (Features, Contracts).
  - [x] Gom Auths, Users, UserAddresses, Security/RBAC.
  - [x] Định nghĩa `IIdentityModule` cung cấp dịch vụ tra cứu người dùng và xác thực địa chỉ.

- [x] **2.5.3. Module Marketing (Khuyến mãi, Giảm giá & Đánh giá)** `[Ưu tiên: Cao]`
  - [x] Tổ chức thư mục `Modules/Marketing` (Features, Contracts).
  - [x] Gom Coupons, Promotions, ProductReviews.
  - [x] Định nghĩa `IMarketingModule` cho tính chiết khấu đơn hàng.

- [x] **2.5.4. Module Inventory (Quản lý Tồn kho & Tranh chấp)** `[Ưu tiên: Rất cao]`
  - [x] Tổ chức thư mục `Modules/Inventory` (Features, Contracts).
  - [x] Đóng gói nghiệp vụ giữ kho (Reserve), trừ kho (Commit), nhả kho (Release) và Concurrency Token.
  - [x] Định nghĩa `IInventoryModule`.

- [x] **2.5.5. Module Catalog (Sản phẩm, Danh mục, Biến thể & Media)** `[Ưu tiên: Cao]`
  - [x] Tổ chức thư mục `Modules/Catalog` (Features, Contracts).
  - [x] Gom Products, Categories, Brands, Attributes, Collections, HeroSlides, Uploads.
  - [x] Định nghĩa `ICatalogModule` cung cấp snapshot SKU và thông tin sản phẩm.

- [x] **2.5.6. Module Ordering (Giỏ hàng, Đặt hàng & Sự kiện In-Process)** `[Ưu tiên: Rất cao]`
  - [x] Tổ chức thư mục `Modules/Ordering` (Features, Events, Contracts).
  - [x] Gom Carts, Checkouts, Orders, Shipments, Stats, Status.
  - [x] Cắt đứt phụ thuộc trực tiếp, tích hợp IOrderingModule.
  - [x] Tích hợp MediatR In-Process Events (PaymentSucceededOrderHandler).

---

### 🟠 Giai Đoạn 3: Tích Hợp Cổng Thanh Toán & Vận Chuyển Thật (External Integrations)
*Mục tiêu: Kết nối hệ sinh thái thanh toán và vận chuyển thực tế tại Việt Nam.*

- [x] **3.1. Cổng Thanh Toán Thực Tế & Webhook Server-to-Server** `[Ưu tiên: Rất cao]`
  - [x] Lựa chọn cổng thanh toán: **SePay (Sacombank)** (Tạo mã VietQR động trực tiếp tới tài khoản Sacombank `070118506098` - PHAM DUC TAM).
  - [x] Lựa chọn 2 tích hợp Frontend: Trả về link ảnh QR trực tiếp `https://qr.sepay.vn/img?...` để Frontend hiển thị trong Modal/Dialog thanh toán thay vì redirect rời khỏi trang web.
  - [x] Viết [SePayGateway.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Infrastructure/Payments/SePayGateway.cs) triển khai `IPaymentGateway` tự động tạo link ảnh VietQR SePay.
  - [x] Tạo Endpoint nhận Webhook: `POST /api/v1/payment/webhook` ([PaymentWebhook.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Features/Payments/PaymentWebhook.cs)).
    - [x] Kiểm tra API Key xác thực từ SePay Webhook.
    - [x] Trích xuất mã đơn hàng `ORD{id}` từ nội dung chuyển khoản `transactionContent`.
    - [x] Tự động cập nhật `Payment.Status = Paid`, `Order.Status = Paid`.
    - [x] Trừ `QuantityOnHand` và giải phóng `QuantityReserved` an toàn trong Transaction.
    - [x] Đảm bảo cơ chế Idempotency (xử lý an toàn nếu Webhook bị gọi lặp lại nhiều lần).

- [x] **3.2. Tính Phí Vận Chuyển Động (Dynamic Shipping Fee Calculation)** `[Ưu tiên: Trung bình]`
  - [x] Thay thế mức phí `30000` cố định trong code bằng rule engine nội bộ linh hoạt theo Tỉnh/Thành & Freeship.
  - [x] Xây dựng Contract [IShippingFeeCalculator.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Modules/Ordering/Contracts/IShippingFeeCalculator.cs) & service [ShippingFeeCalculator.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Modules/Ordering/Services/ShippingFeeCalculator.cs) với chuẩn hóa tiếng Việt không dấu (Hà Nội / TP.HCM / Đà Nẵng: 20k, Liên tỉnh: 35k, Mặc định: 30k; Freeship cho đơn >= 500k).
  - [x] Cấu hình qua [appsettings.json](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/appsettings.json) (`Shipping:FreeShippingThresholdMinor`, `InnerCityFeeMinor`, `OuterProvinceFeeMinor`).
  - [x] Cập nhật [CheckoutPreview.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Modules/Ordering/Features/Checkouts/CheckoutPreview.cs) và [CreateOrderFromCart.cs](file:///d:/Hutech/DACS/ECOMMERCE_PROJECT/ECommerce_BE/ECommerce_API/Modules/Ordering/Features/Orders/CreateOrderFromCart.cs), kiểm tra tính hợp lệ của địa chỉ và gán gói cước vào `Shipment.ServiceCode`.

---

### 🔵 Giai Đoạn 4: Tối Ưu Hóa & Sẵn Sàng Vận Hành Quy Mô Lớn (Production Scaling)
*Mục tiêu: Đảm bảo hiệu năng cao khi số lượng người dùng và sản phẩm tăng nhanh.*

- [ ] **4.1. Caching với Redis**
  - [ ] Cache cây danh mục sản phẩm (`CategoryTree`) và danh sách danh mục nổi bật.
  - [ ] Cache thông tin chi tiết sản phẩm và các SKU thường xuyên truy cập.
  - [ ] Cơ chế Invalidation: Tự động xóa cache khi Admin cập nhật danh mục hoặc sản phẩm.

- [ ] **4.2. Tối ưu Tìm kiếm & Lọc Sản phẩm (Search & Filtering)**
  - [ ] Đánh Index tối ưu cho các cột hay tìm kiếm (`Name`, `Slug`, `PriceMinor`, `CategoryId`).
  - [ ] Hỗ trợ tìm kiếm tiếng Việt không dấu (Accent-insensitive).

- [ ] **4.3. Kiểm thử Tự động (Testing Suite)**
  - [ ] Viết Unit Tests & Integration Tests cho luồng quan trọng nhất:
    - [ ] Luồng tính tiền giỏ hàng & áp mã giảm giá đa điều kiện.
    - [ ] Luồng giữ hàng và trừ kho đồng thời.
    - [ ] Luồng xác thực chữ ký Webhook thanh toán.

---

## 📝 3. Nhật Ký Tiến Độ (Progress Log)

| Ngày | Hạng mục thực hiện | Người thực hiện | Trạng thái | Ghi chú |
| :---: | :--- | :---: | :---: | :--- |
| **23/09/2026** | Đánh giá toàn diện Backend & Lập file Kế hoạch `PLAN.md` | Antigravity AI | ✅ Hoàn thành | Đạt 85% tiêu chuẩn TMĐT |
| **23/09/2026** | Triển khai Giai đoạn 1.1: Module Product Reviews & Ratings | Antigravity AI | ✅ Hoàn thành | Tạo 3 API (Create, List, Admin) |
| **23/09/2026** | Triển khai Giai đoạn 1.2: Module Email Giao Dịch Đơn Hàng | Antigravity AI | ✅ Hoàn thành | Render HTML Hóa đơn & Email trạng thái |
| **23/09/2026** | Triển khai Giai đoạn 2.1: Xử lý tranh chấp kho hàng | Antigravity AI | ✅ Hoàn thành | RowVersion + Migration + Concurrency catch |
| **23/09/2026** | Triển khai Giai đoạn 2.2: Chuẩn hóa Bảo mật Cấu hình Môi trường | Antigravity AI | ✅ Hoàn thành | Tách mật khẩu Gmail/JWT Key vào User Secrets |
| **24/09/2026** | Triển khai Giai đoạn 3.1: Cổng Thanh Toán SePay (Sacombank) & Webhook | Antigravity AI | ✅ Hoàn thành | SePay Sacombank Gateway + Webhook IPN |
| **07/10/2026** | Tái cấu trúc Giai đoạn 2.5.1: Đóng gói Module Payments | Antigravity AI | ✅ Hoàn thành | Tạo Modules/Payments (Contracts, Events, Features) |
| **07/10/2026** | Tái cấu trúc Giai đoạn 2.5.2: Đóng gói Module Identity | Antigravity AI | ✅ Hoàn thành | Gom Auths, Users, Addresses, Security + IIdentityModule |
| **07/10/2026** | Tái cấu trúc Giai đoạn 2.5.3: Đóng gói Module Marketing | Antigravity AI | ✅ Hoàn thành | Gom Coupons, Promotions, Reviews + IMarketingModule |
| **07/10/2026** | Tái cấu trúc Giai đoạn 2.5.4: Đóng gói Module Inventory | Antigravity AI | ✅ Hoàn thành | Đóng gói quản lý tồn kho, giữ/trừ/nhả kho + IInventoryModule |
| **07/10/2026** | Tái cấu trúc Giai đoạn 2.5.5: Đóng gói Module Catalog | Antigravity AI | ✅ Hoàn thành | Gom Products, Categories, Brands, Attributes + ICatalogModule |
| **07/10/2026** | Triển khai Giai đoạn 3.2: Tính Phí Vận Chuyển Động | Antigravity AI | ✅ Hoàn thành | Engine tính cước nội bộ: Nội thành 20k, Liên tỉnh 35k, Freeship >= 500k |
| **07/10/2026** | Chuẩn hóa Middleware & Tích hợp MediatR ValidationBehavior | Antigravity AI | ✅ Hoàn thành | Sắp xếp lại pipeline Program.cs, tự động bắt lỗi FluentValidation 422 |
| **07/10/2026** | Dọn dẹp Dead Code & Loại bỏ gói Package lỗi thời | Antigravity AI | ✅ Hoàn thành | Gỡ AutoMapper (xóa lỗ hổng NU1903), gỡ Controllers, xóa folder rác |
| **07/11/2026** | Nâng cấp Image Storage Service & Vá lỗi Categories Image Move | Antigravity AI | ✅ Hoàn thành | Chuẩn hóa `ExtractRelativePath`, Streaming I/O giảm RAM, an toàn xóa/chuyển ảnh |
| **07/11/2026** | Tích hợp Content-Based Image Deduplication (SHA-256) | Antigravity AI | ✅ Hoàn thành | Nhận diện ảnh trùng lặp qua dấu vân tay SHA-256, tiết kiệm đĩa, an toàn khi xóa ảnh dùng chung |
| **07/11/2026** | Nâng cấp Backend Hướng 2: In-Header Column Filtering & Tài liệu API cho FE | Antigravity AI | ✅ Hoàn thành | Hỗ trợ lọc theo cột (ID, Name, Brand, Category, Status, Price Range, Date Range, Multi-Sort) cho Products, Orders, Categories, Brands + Tài liệu tích hợp chuẩn hóa |
| **07/11/2026** | Nâng cấp Nhóm 2: Lọc Header cho 7 danh sách mở rộng (Tickets, Khuyến mãi, Users, Attributes, Reviews, Carts, Collections) | Antigravity AI | ✅ Hoàn thành | Đạt 100% độ phủ In-Header Filters cho toàn bộ 12 danh sách trong hệ thống + Tài liệu GROUP_2_HEADER_FILTERS_SPEC |
| **08/11/2026** | Khắc phục triệt để lỗi ghi đè bộ lọc Frontend (`ProductList`, `useTableUrlFilters`, `HeaderColumnFilterPopover`) | Antigravity AI | ✅ Hoàn thành | Chuyển `useTableUrlFilters` sang functional update, gom batch `apply()` và `onFiltersChange`, sync hai chiều Toolbar & Header Table |
| *Tiếp theo* | *Giai đoạn 4.1: Caching với Redis* | ... | ⏳ Chờ thực hiện | |

---

## 💡 Hướng Dẫn Sử Dụng File Này
1. Bạn có thể mở file này bất cứ lúc nào tại đường dẫn `ECommerce_BE/PLAN.md` để theo dõi tiến độ.
2. Khi hoàn thành xong một tính năng nào, chúng ta sẽ đánh dấu `[x]` vào ô tương ứng và cập nhật vào bảng **Nhật Ký Tiến Độ**.
3. Bạn có thể yêu cầu thực hiện từng mục nhỏ bất kỳ lúc nào, ví dụ: *"Hãy làm mục 1.1 Reviews"* hoặc *"Hãy làm mục 2.1 Concurrency"*.
