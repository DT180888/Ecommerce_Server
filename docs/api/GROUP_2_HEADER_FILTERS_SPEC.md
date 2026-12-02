# TÀI LIỆU KỸ THUẬT: NÂNG CẤP BỘ LỌC HEADER CHO NHÓM TIÊU CHUẨN (GROUP 2)

> **Dành cho:** Frontend Developers & QA Team  
> **Trạng thái Backend:** Đã nâng cấp & kiểm thử biên dịch 100% (`Build succeeded - 0 Errors, 0 Warnings`)  
> **Đường dẫn file:** `docs/api/GROUP_2_HEADER_FILTERS_SPEC.md`  
> **Mục tiêu:** Cung cấp đặc tả chi tiết các tham số lọc tại Header cho toàn bộ **7 danh sách quản trị mở rộng** (CRM Tickets, Khuyến mãi, Người dùng, Thuộc tính, Đánh giá, Giỏ hàng bỏ rơi, Bộ sưu tập).

---

## MỤC LỤC
1. [Tổng Quan Nhóm 2](#1-tổng-quan-nhóm-2)
2. [Chi Tiết 7 Danh Sách Đã Được Nâng Cấp](#2-chi-tiết-7-danh-sách-đã-được-nâng-cấp)
   - [2.1. Quản lý Khuyến mãi (`GET /api/v1/promotions`)](#21-quản-lý-khuyến-mãi-get-apiv1promotions)
   - [2.2. Phiếu Hỗ Trợ CRM (`GET /api/v1/admin/tickets`)](#22-phiếu-hỗ-trợ-crm-get-apiv1admintickets)
   - [2.3. Quản lý Người dùng Admin (`GET /api/v1/admin/users`)](#23-quản-lý-người-dùng-admin-get-apiv1adminusers)
   - [2.4. Quản lý Thuộc tính Sản phẩm (`GET /api/v1/attributes`)](#24-quản-lý-thuộc-tính-sản-phẩm-get-apiv1attributes)
   - [2.5. Quản lý Giỏ hàng Bỏ rơi CRM (`GET /api/v1/admin/abandoned-carts`)](#25-quản-lý-giỏ-hàng-bỏ-rơi-crm-get-apiv1adminabandoned-carts)
   - [2.6. Quản lý Đánh giá Admin (`GET /api/v1/admin/reviews`)](#26-quản-lý-đánh-giá-admin-get-apiv1adminreviews)
   - [2.7. Quản lý Bộ sưu tập (`GET /api/v1/collections`)](#27-quản-lý-bộ-sưu-tập-get-apiv1collections)
3. [Bảng Tra Cứu Nhanh Cho Lập Trình Viên Frontend](#3-bảng-tra-cứu-nhanh-cho-lập-trình-viên-frontend)

---

## 1. TỔNG QUAN NHÓM 2

Toàn bộ 7 danh sách thuộc Nhóm Tiêu Chuẩn đã được nâng cấp theo chuẩn thiết kế **Hướng 2 (In-Header Column Filters)**:
* **Hỗ trợ đầy đủ các kiểu UI Popover:** Text (contains), Checkbox Multi-select, Dropdown Boolean, Numeric Range (Min-Max), Date Range (From-To).
* **Chuẩn hóa tham số phân trang:** Tiếp nhận cả `size` lẫn `pageSize` (mặc định: `20` hoặc `10`), tự động clamp an toàn từ `1` đến `100`.
* **Sắp xếp linh hoạt (`sortBy` & `sortDir`):** Hỗ trợ `asc` / `desc` theo mọi cột dữ liệu chính.

---

## 2. CHI TIẾT 7 DANH SÁCH ĐÃ ĐƯỢC NÂNG CẤP

---

### 2.1. Quản lý Khuyến mãi (`GET /api/v1/promotions`)

* **Component Frontend:** `apps/crm-admin/src/components/promotion/catalog-list/PromotionList.tsx`
* **Endpoint:** `GET /api/v1/promotions`
* **Quyền:** Public / Admin

#### Bảng tham số bộ lọc Header:

| Cột trên UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Mã KM** | `code` | `string` | Input Text | Lọc mã: `code=SUMMER2026` |
| **Tên chương trình**| `name` | `string` | Input Text | Lọc tên: `name=Khuyến mãi hè` |
| **Loại giảm giá** | `type` | `byte` | Dropdown Select | `1`: Phần trăm (%), `2`: Tiền mặt (VND) |
| **Phạm vi (Scope)** | `scope` | `byte` | Dropdown Select | `0`: Đơn hàng, `1`: Danh mục, `2`: Sản phẩm |
| **Trạng thái** | `isActive` | `boolean` | Dropdown Select | `isActive=true` (Đang chạy) / `false` (Đã tắt) |
| **Ngày bắt đầu** | `startsFrom` & `startsTo` | `ISO Date` | 2 Datepicker | `startsFrom=2026-06-01&startsTo=2026-06-30` |
| **Ngày kết thúc** | `endsFrom` & `endsTo` | `ISO Date` | 2 Datepicker | `endsFrom=2026-06-30&endsTo=2026-07-31` |
| **Tìm kiếm chung** | `search` | `string` | Input Search | Tìm trên cả Code và Name |
| **Phân trang** | `page` / `pageNumber`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` (hoặc `pageSize=20`) |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `name`, `code`, `value`, `starts`, `ends`, `redemptions`, `status`, `id` (`sortDir=asc|desc`).

---

### 2.2. Phiếu Hỗ Trợ CRM (`GET /api/v1/admin/tickets`)

* **Component Frontend:** `TicketList.tsx` (CRM Portal)
* **Endpoint:** `GET /api/v1/admin/tickets`
* **Quyền:** `Permissions.Users.View` (Yêu cầu Header `Authorization: Bearer <TOKEN>`)

#### Bảng tham số bộ lọc Header:

| Cột trên UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Mã Ticket** | `ticketCode` | `string` | Input Text | Lọc mã: `ticketCode=TK-2026-001` |
| **Chủ đề** | `subject` | `string` | Input Text | Lọc tiêu đề: `subject=lỗi thanh toán` |
| **Mã đơn hàng** | `orderNumber` | `string` | Input Text | Lọc theo đơn: `orderNumber=ORD-2026` |
| **Phân loại** | `category` | `string` | Dropdown Select | `Returns`, `Technical`, `Billing`, `General` |
| **Mức ưu tiên** | `priority` | `string` | Dropdown Select | `Low`, `Medium`, `High`, `Urgent` |
| **Trạng thái** | `statuses` hoặc `status` | `string` | Multi-select Checkbox list | `statuses=Open,InProgress,WaitingForCustomer` |
| **Người phụ trách**| `assignedAdminId` | `string` | Dropdown Select | ID nhân viên admin: `assignedAdminId=usr_admin_1` |
| **Đổi trả (RMA)** | `hasRma` | `boolean` | Dropdown Select | `hasRma=true` (Có yêu cầu RMA) / `false` |
| **Ngày tạo** | `createdFrom` & `createdTo` | `ISO Date` | 2 Datepicker | `createdFrom=2026-03-01&createdTo=2026-03-31` |
| **Ngày giải quyết**| `resolvedFrom` & `resolvedTo` | `ISO Date` | 2 Datepicker | `resolvedFrom=2026-03-01&resolvedTo=2026-03-31` |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `code`, `subject`, `priority`, `category`, `status`, `resolved`, `created` (`sortDir=asc|desc`).

---

### 2.3. Quản lý Người dùng Admin (`GET /api/v1/admin/users`)

* **Component Frontend:** `apps/crm-admin/src/components/user/catalog-list/UserList.tsx`
* **Column Hook:** `useUserColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/users`
* **Quyền:** `Permissions.Users.View`

#### Bảng tham số bộ lọc Header:

| Cột trên UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Email** | `email` | `string` | Input Text | Lọc email: `email=@gmail.com` |
| **Họ và tên** | `fullName` | `string` | Input Text | Tìm tên: `fullName=Nguyen Van` |
| **Số điện thoại** | `phone` | `string` | Input Text | Tìm SĐT: `phone=0988` |
| **Vai trò (Role)** | `role` | `string` | Dropdown Select | `role=Admin`, `role=Customer`, `role=Staff` |
| **Khóa tài khoản** | `isLocked` | `boolean` | Dropdown Select | `isLocked=true` (Bị khóa) / `isLocked=false` (Bình thường) |
| **Ngày đăng ký** | `createdFrom` & `createdTo` | `ISO Date` | 2 Datepicker | `createdFrom=2026-01-01&createdTo=2026-03-31` |
| **Tìm kiếm chung** | `search` | `string` | Global Search Input | Tìm trên cả Email và Username |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `email`, `username`, `id` (`sortDir=asc|desc`).

---

### 2.4. Quản lý Thuộc tính Sản phẩm (`GET /api/v1/attributes`)

* **Component Frontend:** `apps/crm-admin/src/components/attribute/catalog-list/AttributeList.tsx`
* **Column Hook:** `useAttributeColumns.tsx`
* **Endpoint:** `GET /api/v1/attributes`
* **Quyền:** Public / Admin

#### Bảng tham số bộ lọc Header:

| Cột trên UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Tên thuộc tính** | `name` | `string` | Input Text | Lọc tên: `name=Màu sắc` |
| **Slug** | `slug` | `string` | Input Text | Lọc slug: `slug=color` |
| **Kiểu dữ liệu** | `dataType` | `byte` | Dropdown Select | `1`: String, `2`: Number, `3`: Boolean, `4`: Option |
| **Đơn vị tính** | `unit` | `string` | Input Text | Lọc đơn vị: `unit=GB`, `unit=cm` |
| **Biến thể SKU** | `isVariant` | `boolean` | Dropdown Select | `isVariant=true` (Dùng tạo SKU) / `false` |
| **Bộ lọc bộ sưu tập**| `isFilterable` | `boolean` | Dropdown Select | `isFilterable=true` (Cho phép lọc ở Catalog) |
| **Ngày tạo** | `createdFrom` & `createdTo` | `ISO Date` | 2 Datepicker | `createdFrom=2026-01-01&createdTo=2026-12-31` |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `name`, `slug`, `datatype`, `isvariant`, `isfilterable`, `created` (`sortDir=asc|desc`).

---

### 2.5. Quản lý Giỏ hàng Bỏ rơi CRM (`GET /api/v1/admin/abandoned-carts`)

* **Component Frontend:** `apps/crm-admin/src/pages/cart/AbandonedCartsPage.tsx`
* **Column Hook:** `useAbandonedCartColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/abandoned-carts`
* **Quyền:** `Permissions.Users.View`

#### Bảng tham số bộ lọc Header:

| Cột trên UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Tên khách hàng** | `customerName` | `string` | Input Text | Lọc tên khách: `customerName=Mai` |
| **Email khách** | `customerEmail` | `string` | Input Text | Lọc email: `customerEmail=user@` |
| **Số điện thoại** | `customerPhone` | `string` | Input Text | Lọc SĐT: `customerPhone=0912` |
| **Tổng tiền giỏ** | `minTotalMinor` & `maxTotalMinor` | `long` (Minor/VND) | 2 Input Number | `minTotalMinor=1000000&maxTotalMinor=5000000` |
| **Đã khôi phục** | `isRecovered` | `boolean` | Dropdown Select | `isRecovered=true` (Đã quay lại mua) / `false` |
| **Hoạt động cuối** | `from` & `to` | `ISO Date` | 2 Datepicker | `from=2026-03-01&to=2026-03-07` |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `total` (Tổng tiền), `items` (Số món), `customer` (Tên khách), `email`, `recovery` (Số lần gửi mail nhắc), `activity` (Hoạt động cuối, mặc định).

---

### 2.6. Quản lý Đánh giá Admin (`GET /api/v1/admin/reviews`)

* **Component Frontend:** `apps/crm-admin/src/pages/review/ReviewListPage.tsx`
* **Column Hook:** `useReviewColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/reviews`
* **Quyền:** `Permissions.Products.View` / Admin

#### Bảng tham số bộ lọc Header:

| Cột trên UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Sản phẩm (ID)** | `productId` | `long` | Input Number | Lọc theo ID sản phẩm: `productId=105` |
| **Số sao (Rating)**| `ratings` hoặc `rating` | `string` / `byte` | Multi-select Checkbox | Lọc nhiều mức sao: `ratings=1,2` (hoặc `rating=5`) |
| **Trạng thái duyệt**| `isApproved` | `boolean` | Dropdown Select | `isApproved=true` (Đã duyệt) / `isApproved=false` (Chờ duyệt) |
| **Tiêu đề** | `title` | `string` | Input Text | Lọc tiêu đề: `title=rất tốt` |
| **Nội dung** | `content` | `string` | Input Text | Lọc nội dung: `content=pin trâu` |
| **Ngày đánh giá** | `createdFrom` & `createdTo` | `ISO Date` | 2 Datepicker | `createdFrom=2026-03-01&createdTo=2026-03-31` |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `rating` (Số sao), `product` (Sản phẩm), `approved` (Trạng thái duyệt), `created` (Mới nhất, mặc định).

---

### 2.7. Quản lý Bộ sưu tập (`GET /api/v1/collections`)

* **Component Frontend:** `apps/crm-admin/src/components/collection/catalog-list/CollectionList.tsx`
* **Column Hook:** `useCollectionColumns.tsx`
* **Endpoint:** `GET /api/v1/collections`
* **Quyền:** Public / Admin

#### Bảng tham số bộ lọc Header:

| Cột trên UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Tên bộ sưu tập**| `name` | `string` | Input Text | Lọc tên: `name=Hè 2026` |
| **Đường dẫn (Slug)**| `slug` | `string` | Input Text | Lọc slug: `slug=he-2026` |
| **Trạng thái** | `isActive` | `boolean` | Dropdown Select | `isActive=true` (Hiển thị) / `false` (Ẩn) |
| **Ngày tạo** | `createdFrom` & `createdTo` | `ISO Date` | 2 Datepicker | `createdFrom=2026-01-01&createdTo=2026-12-31` |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `name`, `slug`, `status`, `id`, `created` (`sortDir=asc|desc`).

---

## 3. BẢNG TRA CỨU NHANH CHO LẬP TRÌNH VIÊN FRONTEND

| Danh Sách | Endpoint | Các Cột Lọc Header Nổi Bật | Cột Sắp Xếp |
| :--- | :--- | :--- | :--- |
| **Khuyến mãi** | `GET /api/v1/promotions` | `code`, `name`, `type`, `scope`, `isActive`, `startsFrom/To`, `endsFrom/To` | `name`, `code`, `value`, `starts`, `ends`, `redemptions`, `status` |
| **Ticket CRM** | `GET /api/v1/admin/tickets` | `ticketCode`, `subject`, `orderNumber`, `category`, `priority`, `statuses`, `assignedAdminId`, `hasRma`, `createdFrom/To`, `resolvedFrom/To` | `code`, `subject`, `priority`, `category`, `status`, `resolved`, `created` |
| **Người dùng** | `GET /api/v1/admin/users` | `email`, `fullName`, `phone`, `role`, `isLocked`, `createdFrom/To` | `email`, `username`, `id` |
| **Thuộc tính** | `GET /api/v1/attributes` | `name`, `slug`, `dataType`, `unit`, `isVariant`, `isFilterable`, `createdFrom/To` | `name`, `slug`, `datatype`, `isvariant`, `isfilterable`, `created` |
| **Giỏ hàng bỏ rơi**| `GET /api/v1/admin/abandoned-carts` | `customerName`, `customerEmail`, `customerPhone`, `minTotalMinor/maxTotalMinor`, `isRecovered`, `from/to` | `total`, `items`, `customer`, `email`, `recovery`, `activity` |
| **Đánh giá** | `GET /api/v1/admin/reviews` | `productId`, `ratings` (multi-select), `isApproved`, `title`, `content`, `createdFrom/To` | `rating`, `product`, `approved`, `created` |
| **Bộ sưu tập** | `GET /api/v1/collections` | `name`, `slug`, `isActive`, `createdFrom/To` | `name`, `slug`, `status`, `id`, `created` |

> [!NOTE]
> Kết hợp cả Nhóm 1 (5 danh sách) và Nhóm 2 (7 danh sách), toàn bộ **12 danh sách bảng dữ liệu** trên toàn hệ thống Backend hiện tại đã được đồng bộ chuẩn hóa 100% về cơ chế **In-Header Column Filters** và **Phân trang an toàn (`size`/`pageSize`)**.

