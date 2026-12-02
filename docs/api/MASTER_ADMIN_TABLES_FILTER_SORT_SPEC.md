# TÀI LIỆU KỸ THUẬT TOÀN DIỆN: CHUẨN BỘ LỌC HEADER & SẮP XẾP ADMIN (IN-HEADER FILTERS & SORTING SPEC)

> **Dành cho:** Frontend Developers, Backend Developers, QA Team  
> **Trạng thái:** Đã hoàn thiện & kiểm thử biên dịch 100% trên cả Backend (.NET 8) và Frontend (React 18 + Vite)  
> **Đường dẫn tài liệu:** `docs/api/MASTER_ADMIN_TABLES_FILTER_SORT_SPEC.md`  
> **Cập nhật lần cuối:** 2026-11-08  

---

## MỤC LỤC
1. [Nguyên Tắc Thiết Kế & Quy Chuẩn URL Contract](#1-nguyên-tắc-thiết-kế--quy-chuẩn-url-contract)
2. [Cơ Chế Hoạt Động & Lưu Ý Kỹ Thuật Frontend](#2-cơ-chế-hoạt-động--lưu-ý-kỹ-thuật-frontend)
3. [Đặc Tả Chi Tiết Toàn Bộ 13 Danh Sách Quản Trị](#3-đặc-tả-chi-tiết-toàn-bộ-13-danh-sách-quản-trị)
   - [3.1. Quản lý Sản phẩm (`GET /api/v1/products`)](#31-quản-lý-sản-phẩm-get-apiv1products)
   - [3.2. Quản lý Đơn hàng (`GET /api/v1/admin/orders`)](#32-quản-lý-đơn-hàng-get-apiv1adminorders)
   - [3.3. Quản lý Tồn kho Biến thể SKU (`GET /api/v1/admin/skus`)](#33-quản-lý-tồn-kho-biến-thể-sku-get-apiv1adminskus)
   - [3.4. Quản lý Thương hiệu (`GET /api/v1/brands`)](#34-quản-lý-thương-hiệu-get-apiv1brands)
   - [3.5. Quản lý Danh mục (`GET /api/v1/categories`)](#35-quản-lý-danh-mục-get-apiv1categories)
   - [3.6. Quản lý Bộ sưu tập (`GET /api/v1/collections`)](#36-quản-lý-bộ-sưu-tập-get-apiv1collections)
   - [3.7. Quản lý Thuộc tính Sản phẩm (`GET /api/v1/attributes`)](#37-quản-lý-thuộc-tính-sản-phẩm-get-apiv1attributes)
   - [3.8. Quản lý Khuyến mãi (`GET /api/v1/promotions`)](#38-quản-lý-khuyến-mãi-get-apiv1promotions)
   - [3.9. Quản lý Người dùng (`GET /api/v1/admin/users`)](#39-quản-lý-người-dùng-get-apiv1adminusers)
   - [3.10. Quản lý Đánh giá (`GET /api/v1/admin/reviews`)](#310-quản-lý-đánh-giá-get-apiv1adminreviews)
   - [3.11. Quản lý Giỏ hàng Bỏ rơi (`GET /api/v1/admin/abandoned-carts`)](#311-quản-lý-giỏ-hàng-bỏ-rơi-get-apiv1adminabandoned-carts)
   - [3.12. Quản lý Banner Quảng cáo (`GET /api/v1/hero-slides`)](#312-quản-lý-banner-quảng-cáo-get-apiv1hero-slides)
   - [3.13. Phiếu Hỗ Trợ CRM Ticket (`GET /api/v1/admin/tickets`)](#313-phiếu-hỗ-trợ-crm-ticket-get-apiv1admintickets)
4. [Mã Mẫu Frontend Chuẩn (React + Hook Blueprint)](#4-mã-mẫu-frontend-chuẩn-react--hook-blueprint)
5. [Bảng Tra Cứu Nhanh Cho Lập Trình Viên](#5-bảng-tra-cứu-nhanh-cho-lập-trình-viên)

---

## 1. NGUYÊN TẮC THIẾT KẾ & QUY CHUẨN URL CONTRACT

Hệ thống quản trị áp dụng mô hình **In-Header Filters & Sorting (Hướng 2)**: Mỗi tiêu đề cột (`<th>`) trên bảng dữ liệu đều được tích hợp nút trigger sắp xếp và icon phễu mở Popover lọc dữ liệu theo kiểu dữ liệu của cột đó.

### 1.1. Chuẩn hóa Sắp xếp (Sorting)
Frontend sử dụng hook chuẩn `useTableUrlFilters`, tự động đưa 2 tham số lên URL:
* **`sortBy`**: Tên trường cần sắp xếp (ví dụ: `name`, `priceMinor`, `createdAt`, `stock`, `status`, `id`).
* **`sortDir`**: Chiều sắp xếp, chỉ nhận một trong hai giá trị:
  * `asc`: Tăng dần (A-Z, nhỏ đến lớn, cũ đến mới).
  * `desc`: Giảm dần (Z-A, lớn đến nhỏ, mới nhất lên đầu).

> **Khả năng tương thích ngược của Backend:**
> Backend hỗ trợ cả tham số rời (`sortBy=price&sortDir=asc`) lẫn tham số gộp legacy (`sortBy=price_asc` hoặc `sort=price_desc`). Backend luôn bóc tách an toàn và không bao giờ crash nếu tham số bị trống.

### 1.2. Chuẩn hóa Phân trang (Pagination)
* **`page`**: Số thứ tự trang (bắt đầu từ `1`, mặc định `1`).
* **`size`** hoặc **`pageSize`**: Kích thước trang. Backend tự động ép giới hạn an toàn `Math.Clamp(size, 1, 100)`. Mặc định thường là `10`, `15` hoặc `20`.

### 1.3. Chuẩn hóa Kiểu Bộ Lọc (Filter Types)

| Kiểu Bộ Lọc UI | Kiểu dữ liệu | Quy ước URL Param | Ví dụ URL | Hành vi Backend |
| :--- | :--- | :--- | :--- | :--- |
| **Input Text** | Chuỗi | `[paramKey]=value` | `name=Dell&skuCode=IP15` | Tìm kiếm chuỗi con chứa (contains case-insensitive), tự động `.Trim()`. |
| **Dropdown Select** | Boolean / Byte | `[paramKey]=true/false` hoặc `number` | `isActive=true&type=1` | So khớp chính xác giá trị enum hoặc boolean. |
| **Multi-Select** | Danh sách | `[paramKey]=val1,val2,val3` | `statuses=1,2,3&brandIds=2,5` | Tách chuỗi theo dấu phẩy `,` và áp dụng `.Contains()` trong mệnh đề SQL. |
| **Number Range** | Số nguyên / Tiền tệ | `min[Param]=x&max[Param]=y` | `minPrice=5000000&maxPrice=15000000` | Điều kiện `>= min` và `<= max`. |
| **Date Range** | Ngày tháng ISO | `[param]From=...&[param]To=...` | `createdFrom=2026-03-01&createdTo=2026-03-31` | `>= From` và `<= To`. Backend tự động tính `To` đến hết ngày `23:59:59.999`. |

### 1.4. Cấu trúc Response JSON Chuẩn

```json
{
  "success": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "items": [ /* Danh sách bản ghi */ ],
    "page": 1,
    "size": 20,
    "total": 128
  }
}
```

### 1.5. Động Cơ Lọc Khuyến Mãi Đa Chiều (Unified Multi-Dimensional Promotion Filtering Engine)
Hệ thống Catalog (`GET /api/v1/products`) và Quản lý biến thể SKU (`GET /api/v1/admin/skus`) hỗ trợ tìm kiếm và lọc khuyến mãi theo 5 chiều kết hợp:

1. **`hasPromotion` (Boolean):**
   * `true`: Chỉ lấy các sản phẩm/SKU đang nằm trong ít nhất 1 chương trình khuyến mãi còn hiệu lực (`IsActive == true` và trong khoảng thời gian `StartsAt <= UtcNow <= EndsAt`).
   * `false`: Chỉ lấy các sản phẩm/SKU không có bất kỳ khuyến mãi nào.
2. **`promotionId` (Integer):** Lọc theo ID của một chiến dịch cụ thể (ví dụ: `promotionId=5`).
3. **`promotionType` (Byte):** Lọc theo hình thức giảm giá:
   * `0`: Giảm theo tỷ lệ Phần trăm (`Percentage %`).
   * `1`: Giảm theo Số tiền mặt cố định (`Fixed Amount VNĐ`).
4. **`promotionScope` (Byte):** Lọc theo phạm vi áp dụng:
   * `0`: Áp dụng toàn sàn / Toàn hệ thống (`Order`).
   * `1`: Áp dụng theo Danh mục (`Category`).
   * `2`: Áp dụng theo Sản phẩm cụ thể (`Product`).
   * `3`: Áp dụng theo Bộ sưu tập (`Collection`).
5. **`promotionName` (String):** Tìm kiếm tự do theo Tên chiến dịch khuyến mãi hoặc Mã Voucher/Code (hỗ trợ tìm kiếm chuỗi con `Contains`, case-insensitive).

> **Ghi chú trải nghiệm UI trên Header Table (Kiến trúc Tinh giản: Search Dropdown trên đỉnh + Trạng thái & Hình thức bên dưới):**  
> Bộ lọc cột *Khuyến mãi* (`type: "promotion-tabs"`) được thiết kế tinh giản tối đa, không đưa Scope vào Popover để tránh trùng lặp với cột Danh mục & Bộ sưu tập:  
> 1. **Phần trên (Search & Autocomplete Select):** Ô Input tìm kiếm tự do theo Tên hoặc Mã Voucher (`promotionName`). Ngay bên dưới là danh sách chiến dịch đang kích hoạt (`promotionId`) tự động lọc theo từ khóa nhập để click chọn nhanh (hoặc gõ từ khóa tự do).  
> 2. **Phần dưới (Trạng thái & Hình thức giảm giá):**  
>    * **1. Trạng thái:** `[ Tất cả ]`, `[ ★ Có KM ]`, `[ ✕ Không có KM ]`. Khi chọn `✕ Không có KM`, hệ thống tự động ẩn phần Hình thức và hiển thị banner thông báo đang lọc sản phẩm nguyên giá.  
>    * **2. Hình thức giảm giá (Type):** Mở khi chọn `★ Có KM` hoặc `Tất cả`: `[ Tất cả ]`, `[ 🏷️ Giảm % ]`, `[ 💵 Giảm VNĐ ]`.  
> Backend vẫn giữ nguyên và hỗ trợ đầy đủ `promotionScope` cho các kịch bản tích hợp và báo cáo chuyên sâu.

---

## 2. CƠ CHẾ HOẠT ĐỘNG & LƯU Ý KỸ THUẬT FRONTEND

### 2.1. Vấn đề Stale Closure của React Router v7 & Giải pháp `onColumnFiltersChange`
Trong React Router v7 (`react-router-dom`), hook `useSearchParams` không xếp hàng các cập nhật state liên tiếp trong cùng một chu kỳ tick.
Khi một Popover cập nhật **nhiều tham số cùng lúc** (ví dụ: `minPrice` VÀ `maxPrice`, hoặc `createdFrom` VÀ `createdTo`), nếu gọi `setFilter(k1, v1)` rồi `setFilter(k2, v2)` riêng rẽ, lần gọi thứ 2 sẽ ghi đè và làm mất giá trị của lần gọi thứ nhất.

* **Giải pháp bắt buộc:** Sử dụng `setFilters(patch: Record<string, any>)` được cung cấp bởi hook `useTableUrlFilters`, và truyền prop:
  ```tsx
  <AdminTable
    columnFilters={filters}
    onColumnFilterChange={setFilter}
    onColumnFiltersChange={setFilters} // <-- BẮT BUỘC
    onResetColumnFilters={resetFilters}
    ...
  />
  ```

---

## 3. ĐẶC TẢ CHI TIẾT TOÀN BỘ 13 DANH SÁCH QUẢN TRỊ

---

### 3.1. Quản lý Sản phẩm (`GET /api/v1/products`)
* **File Frontend:** `components/product/catalog-list/ProductList.tsx`
* **Column Hook:** `useProductColumns.tsx`
* **Endpoint:** `GET /api/v1/products`
* **Quyền hạn:** Public / AllowAnonymous

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **ID** | `productId` | `productId` hoặc `productIds` | Text | `productId`, `id` | `productId=105` hoặc `productIds=101,102` |
| **Tên sản phẩm** | `name` | `name` | Text | `name` | Tìm theo tên: `name=Laptop Dell` |
| **Đường dẫn** | `slug` | `slug` | Text | `slug` | Tìm slug: `slug=dell-xps` |
| **Thương hiệu** | `brandId` | `brandIds` hoặc `brandId`, `brandSlug` | Multi-select | `brand`, `brandId` | `brandIds=1,2,5` hoặc `brandId=1` |
| **Danh mục** | `category` | `categoryIds` hoặc `categoryId`, `categorySlug` | Multi-select | - | `categoryIds=3,7` hoặc `categoryId=3` |
| **Bộ sưu tập** | `collection` | `collectionIds` hoặc `collectionId`, `collectionSlug` | Multi-select | - | `collectionIds=1,4` hoặc `collectionSlug=summer-sale` |
| **Khuyến mãi** | `promotion` | `hasPromotion`, `promotionId`, `promotionType`, `promotionScope`, `promotionName` | Smart Select (Chương trình / Phạm vi / Hình thức) & Text Search | - | `hasPromotion=true`, `promotionType=0` (Giảm %), `promotionScope=2` (Theo SP), `promotionName=Summer`, hoặc `promotionId=5` |
| **Giá bán** | `minPriceMinor` | `minPrice` & `maxPrice` | Number Range | `price`, `minprice`, `minpriceminor` | `minPrice=5000000&maxPrice=15000000` |
| **Trạng thái** | `status` | `statuses` hoặc `status` | Multi-select | `status` | `statuses=0,1` (0: Draft, 1: Published, 2: Archived) |
| **Ngày tạo** | `createdAt` | `createdFrom` & `createdTo` | Date Range | `created`, `createdAt` | `createdFrom=2026-01-01&createdTo=2026-03-31` |
| **Tìm kiếm chung** | - | `keyword` | Text Search | - | Tìm trên tên và mô tả sản phẩm |

#### Dữ liệu quan hệ chi tiết trả về trong mỗi sản phẩm (`ProductDto`):
```json
{
  "productId": 105,
  "name": "Bàn phím cơ không dây AKKO 3084B",
  "slug": "ban-phim-co-akko-3084b",
  "brandId": 4,
  "brandName": "AKKO",
  "minPriceMinor": 1490000,
  "maxPriceMinor": 1890000,
  "thumbnailUrl": "/uploads/products/akko-1.webp",
  "skuCount": 3,
  "categories": [
    { "categoryId": 2, "name": "Bàn phím cơ", "slug": "ban-phim-co" }
  ],
  "collections": [
    { "collectionId": 1, "name": "Hàng mới về 2026", "slug": "hang-moi-ve-2026" }
  ],
  "promotions": [
    { "promotionId": 8, "code": "SALE10", "name": "Giảm 10% Phụ kiện", "type": 1, "value": 10 }
  ]
}
```

---

### 3.2. Quản lý Đơn hàng (`GET /api/v1/admin/orders`)
* **File Frontend:** `components/order/catalog-list/OrderList.tsx`
* **Column Hook:** `useOrderColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/orders`
* **Quyền hạn:** `Permissions.Orders.View` (Yêu cầu Header Bearer Token)

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Mã đơn** | `orderNumber` | `orderNumber` | Text | `orderNumber` | `orderNumber=ORD-2026` |
| **Khách hàng** | `customerName` | `customerName` | Text | `customerName`, `customer` | Tìm theo tên người nhận |
| **Email** | `email` | `email` | Text | `email` | `email=@gmail.com` |
| **User ID** | `userId` | `userId` | Text | - | Tìm chính xác UserId: `userId=usr_102` |
| **Tổng tiền** | `totalMinor` | `minTotal` & `maxTotal` | Number Range | `total`, `totalminor` | `minTotal=500000&maxTotal=2000000` |
| **Trạng thái** | `status` | `statuses` hoặc `status` | Multi-select | `status` | `statuses=1,2,3` (1: Chờ thanh toán, 2: Đã TT, 3: Đang xử lý,...) |
| **Số món** | `itemCount` | - | - | `items`, `itemcount` | Sắp xếp số lượng sản phẩm trong đơn |
| **Ngày tạo** | `createdAt` | `createdFrom` & `createdTo` | Date Range | `created`, `createdAt` | `createdFrom=2026-03-01&createdTo=2026-03-07` |

---

### 3.3. Quản lý Tồn kho Biến thể SKU (`GET /api/v1/admin/skus`)
* **File Frontend:** `components/sku/catalog-list/GlobalSkuList.tsx`
* **Column Hook:** `useSkuColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/skus`
* **Quyền hạn:** `Permissions.Products.View`

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Mã SKU** | `skuCode` | `skuCode` | Text | `skuCode`, `code` | `skuCode=IP15-128-BLK` |
| **Tên sản phẩm** | `productName` | `productName` | Text | `productName`, `name`, `product` | Sắp xếp & tìm theo tên sản phẩm cha |
| **Thương hiệu** | `brand` | `brandIds` hoặc `brandId` | Multi-select | `brand`, `brandName` | `brandIds=1,3` |
| **Danh mục** | `category` | `categoryIds` hoặc `categoryId` | Multi-select | - | `categoryIds=2,4` |
| **Bộ sưu tập** | `collection` | `collectionIds` hoặc `collectionId` | Multi-select | - | `collectionIds=1` |
| **Khuyến mãi** | `promotion` | `hasPromotion`, `promotionId`, `promotionType`, `promotionScope`, `promotionName` | Smart Select (Chương trình / Phạm vi / Hình thức) & Text Search | - | `hasPromotion=true`, `promotionType=0` (Giảm %), `promotionScope=1` (Theo DM), `promotionName=SALE`, hoặc `promotionId=5` |
| **Mã SKU ID** | `skuId` | `skuId` | Text / Number | `id`, `skuId` | `skuId=1420` |
| **Mã SP (ID)** | `productId` | `productId` | Text / Number | - | Lọc tất cả SKU của 1 sản phẩm: `productId=105` |
| **Giá bán** | `priceMinor` | `minPrice` & `maxPrice` | Number Range | `priceMinor`, `price` | `minPrice=10000000&maxPrice=25000000` |
| **Tồn kho tổng** | `stock` | `minStock` & `maxStock` | Number Range | `stock`, `inventory`, `quantityonhand` | `minStock=0&maxStock=5` (Sắp hết hàng) |
| **Tồn khả dụng** | `available` | - | - | `available` | Sắp xếp theo `(QoH - QReserved)` |
| **Trạng thái** | `isActive` | `isActive` | Select Boolean | `isActive`, `active`, `status` | `isActive=true` (Đang bán) / `false` (Ngưng) |

#### Dữ liệu quan hệ chi tiết trả về trong mỗi biến thể (`SkuDto`):
```json
{
  "skuId": 1420,
  "skuCode": "AKKO-3084B-BLUE",
  "priceMinor": 1490000,
  "isActive": true,
  "productId": 105,
  "productName": "Bàn phím cơ không dây AKKO 3084B",
  "quantityOnHand": 25,
  "quantityReserved": 2,
  "available": 23,
  "imageUrl": "/uploads/skus/akko-blue.webp",
  "brandId": 4,
  "brandName": "AKKO",
  "categories": [
    { "categoryId": 2, "name": "Bàn phím cơ", "slug": "ban-phim-co" }
  ],
  "collections": [
    { "collectionId": 1, "name": "Hàng mới về 2026", "slug": "hang-moi-ve-2026" }
  ],
  "promotions": [
    { "promotionId": 8, "code": "SALE10", "name": "Giảm 10% Phụ kiện", "type": 1, "value": 10 }
  ],
  "options": [
    { "attributeId": 3, "attributeName": "Switch", "attributeSlug": "switch", "value": "Blue" }
  ]
}
```

---

### 3.4. Quản lý Thương hiệu (`GET /api/v1/brands`)
* **File Frontend:** `components/brand/catalog-list/BrandList.tsx`
* **Column Hook:** `useBrandColumns.tsx`
* **Endpoint:** `GET /api/v1/brands`
* **Quyền hạn:** Public / AllowAnonymous

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **ID** | `brandId` | `keyword` | Text | `id`, `brandid` | `id=12` |
| **Tên hãng** | `name` | `name` | Text | `name` | `name=Apple` |
| **Đường dẫn** | `slug` | `slug` | Text | `slug` | `slug=apple` |
| **Ngày tạo** | `createdAt` | `createdFrom` & `createdTo` | Date Range | `created`, `createdAt` | `createdFrom=2026-01-01&createdTo=2026-12-31` |

---

### 3.5. Quản lý Danh mục (`GET /api/v1/categories`)
* **File Frontend:** `components/category/catalog-list/CategoryList.tsx`
* **Endpoint:** `GET /api/v1/categories`
* **Quyền hạn:** Public / AllowAnonymous

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Tên danh mục** | `name` | `name` | Text | `name` | `name=Điện thoại` |
| **ID Danh mục** | `categoryId` | `keyword` | Text | `id`, `categoryId` | Sắp xếp theo ID |
| **Đường dẫn** | `slug` | `slug` | Text | `slug` | `slug=dien-thoai` |
| **Danh mục cha**| `parentId` | `parentId` | Dropdown Select | - | `parentId=1` (Lấy danh mục con) |
| **Nổi bật** | `isFeatured` | `isFeatured` | Select Boolean | `isFeatured`, `featured` | `isFeatured=true` |
| **Số sản phẩm** | `productCount` | - | - | `productCount`, `products` | Sắp xếp danh mục có nhiều sản phẩm nhất |
| **Ngày tạo** | `createdAt` | `createdFrom` & `createdTo` | Date Range | `created`, `createdAt` | `createdFrom=2026-01-01&createdTo=2026-06-30` |

---

### 3.6. Quản lý Bộ sưu tập (`GET /api/v1/collections`)
* **File Frontend:** `components/collection/catalog-list/CollectionList.tsx`
* **Column Hook:** `useCollectionColumns.tsx`
* **Endpoint:** `GET /api/v1/collections`
* **Quyền hạn:** Public / AllowAnonymous

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **ID** | `id` | `keyword` | Text | `id`, `collectionId` | `keyword=5` |
| **Tên BST** | `name` | `name` | Text | `name` | `name=Bộ sưu tập Hè` |
| **Đường dẫn** | `slug` | `slug` | Text | `slug` | `slug=summer-collection` |
| **Trạng thái** | `isActive` | `isActive` | Select Boolean | `isActive`, `status` | `isActive=true` |
| **Ngày tạo** | `createdAt` | `createdFrom` & `createdTo` | Date Range | `created`, `createdAt` | `createdFrom=2026-01-01&createdTo=2026-12-31` |

---

### 3.7. Quản lý Thuộc tính Sản phẩm (`GET /api/v1/attributes`)
* **File Frontend:** `components/attribute/catalog-list/AttributeList.tsx`
* **Column Hook:** `useAttributeColumns.tsx`
* **Endpoint:** `GET /api/v1/attributes`
* **Quyền hạn:** Public / AllowAnonymous

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **ID** | `attributeId` | - | - | `id`, `attributeId` | Sắp xếp theo ID thuộc tính |
| **Tên thuộc tính**| `name` | `name` | Text | `name` | `name=Màu sắc` |
| **Slug** | `slug` | `slug` | Text | `slug` | `slug=color` |
| **Đơn vị tính** | `unit` | `unit` | Text | `unit` | `unit=GB`, `unit=cm` |
| **Kiểu dữ liệu** | `dataType` | `dataType` | Dropdown Select | `dataType` | 1: String, 2: Number, 3: Boolean, 4: Option |
| **Biến thể SKU** | `isVariant` | `isVariant` | Select Boolean | `isVariant` | `isVariant=true` (Dùng để sinh SKU) |
| **Bộ lọc Catalog**| `isFilterable`| `isFilterable` | Select Boolean | `isFilterable`| `isFilterable=true` (Hiển thị ở filter ngoài web) |
| **Ngày tạo** | `createdAt` | `createdFrom` & `createdTo` | Date Range | `created`, `createdAt` | `createdFrom=2026-01-01&createdTo=2026-12-31` |

---

### 3.8. Quản lý Khuyến mãi (`GET /api/v1/promotions`)
* **File Frontend:** `components/promotion/catalog-list/PromotionList.tsx`
* **Column Hook:** `usePromotionColumns.tsx`
* **Endpoint:** `GET /api/v1/promotions`
* **Quyền hạn:** Public / Admin

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **ID** | `promotionId` | `code` | Text | `id`, `promotionId` | `code=SUMMER` |
| **Tên chương trình**| `name` | `name` | Text | `name` | `name=Giảm giá hè` |
| **Mã khuyến mãi** | `code` | `code` | Text | `code` | `code=SALE50` |
| **Giá trị giảm** | `value` | `type` | Dropdown Select | `value` | Lọc `type=0` (% Phần trăm), `type=1` (Tiền mặt VND) |
| **Phạm vi** | `scope` | `scope` | Dropdown Select | `scope` | 0: Toàn hệ thống, 1: Theo danh mục, 2: Nhóm sản phẩm |
| **Thời gian** | `time` | `startsFrom` & `startsTo` | Date Range | `time`, `starts`, `startsat` | `startsFrom=2026-06-01&startsTo=2026-06-30` |
| **Hạn kết thúc** | `ends` | `endsFrom` & `endsTo` | Date Range | `ends`, `endsat` | `endsFrom=2026-06-30&endsTo=2026-07-31` |
| **Số lượt dùng** | `redemptions`| - | - | `redemptions` | Sắp xếp theo số lượt đã áp dụng mã |
| **Trạng thái** | `isActive` | `isActive` | Select Boolean | `isActive`, `status` | `isActive=true` |

---

### 3.9. Quản lý Người dùng (`GET /api/v1/admin/users`)
* **File Frontend:** `components/user/catalog-list/UserList.tsx`
* **Column Hook:** `useUserColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/users`
* **Quyền hạn:** `Permissions.Users.View`

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Họ và tên** | `fullName` | `fullName` | Text | `fullName`, `name` | Tìm theo tên khách / nhân viên |
| **Email** | `email` | `email` | Text | `email` | `email=admin@shop.com` |
| **Số điện thoại**| `phone` | `phone` | Text | `phone` | `phone=0988` |
| **Vai trò** | `roles` | `role` | Dropdown Select | - | `role=Admin`, `role=Staff`, `role=Customer` |
| **Khóa tài khoản**| `isLocked` | `isLocked` | Select Boolean | - | `isLocked=true` (Bị khóa) / `false` (Bình thường) |
| **Ngày tham gia**| `createdAt` | `createdFrom` & `createdTo` | Date Range | `createdAt`, `created` | `createdFrom=2026-01-01&createdTo=2026-03-31` |
| **User ID** | `id` | - | - | `id`, `userId` | Sắp xếp theo UserId |
| **Username** | `username` | `search` | Text | `username` | Tìm theo Username hoặc Email |

---

### 3.10. Quản lý Đánh giá (`GET /api/v1/admin/reviews`)
* **File Frontend:** `pages/review/ReviewListPage.tsx`
* **Column Hook:** `components/review/useReviewColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/reviews`
* **Quyền hạn:** `RequireAuthorization()`

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **ID** | `reviewId` | - | - | `id`, `reviewId` | Sắp xếp theo ID đánh giá |
| **Sản phẩm** | `product` | `productId` | Text / Number | `product`, `productId` | `productId=105` |
| **Người đánh giá**| `reviewer` | `createdFrom` & `createdTo`| Date Range | `reviewer`, `reviewerName`, `user` | Lọc theo ngày đánh giá |
| **Số sao** | `rating` | `ratings` hoặc `rating` | Multi-select | `rating` | `ratings=4,5` (Lọc đánh giá 4 & 5 sao) |
| **Nội dung** | `content` | `content` hoặc `title` | Text | `title` | `content=hàng đẹp&title=tuyệt vời` |
| **Duyệt bài** | `isApproved`| `isApproved` | Select Boolean | `isApproved`, `approved` | `isApproved=false` (Đang chờ kiểm duyệt) |
| **Ngày tạo** | `createdAt` | `createdFrom` & `createdTo` | Date Range | `created`, `createdAt` | `createdFrom=2026-03-01&createdTo=2026-03-31` |

---

### 3.11. Quản lý Giỏ hàng Bỏ rơi (`GET /api/v1/admin/abandoned-carts`)
* **File Frontend:** `pages/cart/AbandonedCartsPage.tsx`
* **Column Hook:** `components/cart/useAbandonedCartColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/abandoned-carts`
* **Quyền hạn:** `Permissions.Users.View`

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Mã giỏ** | `cartId` | - | - | `id`, `cartId` | Sắp xếp theo CartId |
| **Khách hàng** | `customer` | `customerName` | Text | `customer`, `name` | `customerName=Nguyen` |
| **Email** | `email` | `customerEmail` | Text | `email` | `customerEmail=@gmail.com` |
| **Số điện thoại**| `phone` | `customerPhone` | Text | - | `customerPhone=0912` |
| **Tổng tiền giỏ**| `totalMinor` | `minTotalMinor` & `maxTotalMinor` | Number Range | `total`, `totalminor` | `minTotalMinor=1000000` |
| **Số món hàng** | `items` | - | - | `items`, `itemcount` | Sắp xếp số lượng món hàng trong giỏ |
| **Lượt cứu giỏ** | `recovery` | `isRecovered` | Select Boolean | `recovery`, `recoverycount` | `isRecovered=true` (Đã cứu thành công) |
| **Hoạt động cuối**| `activity` | `from` & `to` | Date Range | `activity`, `created` | `from=2026-03-01&to=2026-03-15` |

---

### 3.12. Quản lý Banner Quảng cáo (`GET /api/v1/hero-slides`)
* **File Frontend:** `components/hero-slide/catalog-list/HeroSlideList.tsx`
* **Column Hook:** `useHeroSlideColumns.tsx`
* **Endpoint:** `GET /api/v1/hero-slides`
* **Quyền hạn:** Public / AllowAnonymous

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **ID** | `id` | - | - | `id` | Sắp xếp theo SlideId |
| **Thương hiệu** | `brandText` | `brand` | Text | `brand`, `brandText` | `brand=Samsung` |
| **Tiêu đề** | `titleText` | `title` | Text | `title`, `titleText` | `title=Ưu đãi tháng 3` |
| **Thứ tự hiển thị**| `sortOrder` | - | - | `sortOrder` (Mặc định) | Sắp xếp thứ tự trình chiếu banner |
| **Trạng thái** | `isActive` | `isActive` | Select Boolean | `isActive`, `status` | `isActive=true` |
| **Tìm kiếm chung** | - | `keyword` | Text Search | - | Tìm trên cả Tiêu đề và Thương hiệu |

---

### 3.13. Phiếu Hỗ Trợ CRM Ticket (`GET /api/v1/admin/tickets`)
* **File Frontend:** Ticket Management Component (CRM Portal)
* **Endpoint:** `GET /api/v1/admin/tickets`
* **Quyền hạn:** `Permissions.Users.View`

#### Bảng tham số bộ lọc & sắp xếp:
| Cột UI | Key Cột | Tham số Lọc | Kiểu UI | Giá trị sắp xếp (`sortBy`) | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **ID** | `id` | - | - | `id`, `ticketId` | Sắp xếp theo ID |
| **Mã Ticket** | `ticketCode` | `ticketCode` | Text | `ticketCode`, `code` | `ticketCode=TK-2026-001` |
| **Chủ đề** | `subject` | `subject` | Text | `subject` | `subject=Lỗi thanh toán` |
| **Mã đơn hàng** | `orderNumber` | `orderNumber` | Text | `orderNumber`, `order` | `orderNumber=ORD-2026` |
| **Mức ưu tiên** | `priority` | `priority` | Dropdown Select | `priority` | `priority=Urgent` / `High` / `Medium` / `Low` |
| **Phân loại** | `category` | `category` | Dropdown Select | `category` | `category=Technical` / `Billing` / `Returns` |
| **Trạng thái** | `status` | `statuses` hoặc `status` | Multi-select | `status` | `statuses=Open,InProgress,Resolved` |
| **Yêu cầu RMA** | `hasRma` | `hasRma` | Select Boolean | - | `hasRma=true` (Có đổi trả hàng) |
| **Ngày tạo** | `createdAt` | `createdFrom` & `createdTo` | Date Range | `created`, `createdAt` | `createdFrom=2026-03-01&createdTo=2026-03-31` |
| **Ngày giải quyết**| `resolvedAt`| `resolvedFrom` & `resolvedTo`| Date Range | `resolved`, `resolvedAt` | `resolvedFrom=2026-03-01&resolvedTo=2026-03-31` |

---

## 4. MÃ MẪU FRONTEND CHUẨN (REACT + HOOK BLUEPRINT)

Dưới đây là đoạn mã chuẩn mẫu mà lập trình viên Frontend có thể copy & áp dụng cho bất kỳ bảng Admin nào để có đầy đủ tính năng sắp xếp 2 chiều và lọc In-Header:

```tsx
import React, { useMemo } from "react";
import { AdminPageShell, AdminTable, useTableUrlFilters, type AdminTableColumn } from "@shared/ui";
import { useQueryHook } from "@hooks/useYourModule";

export function StandardAdminList() {
  // 1. Khởi tạo Hook chuẩn đồng bộ URL Params
  const {
    filters,
    setFilter,
    setFilters,           // Bắt buộc: Xử lý multi-field update (min-max, date range)
    resetFilters,
    sort,
    handleSortChange,
    page,
    pageSize,
    setPage,
    setPageSize,
  } = useTableUrlFilters({
    defaultPageSize: 20,
    defaultSort: { sortBy: "created", sortDir: "desc" },
  });

  // 2. Định nghĩa Columns có tích hợp Sắp xếp & Popover Lọc
  const columns = useMemo<AdminTableColumn<any>[]>(() => [
    {
      key: "name",
      label: "Tên",
      sortable: true,
      filterConfig: {
        type: "text",
        paramKey: "name",
        placeholder: "Tìm kiếm...",
      },
      render: (item) => <span className="font-medium text-xs">{item.name}</span>,
    },
    {
      key: "priceMinor",
      label: "Giá bán",
      sortable: true,
      filterConfig: {
        type: "number-range",
        paramKey: "price",
        minParamKey: "minPrice",
        maxParamKey: "maxPrice",
        placeholder: "Khoảng giá VND",
      },
      render: (item) => <span>{item.priceMinor.toLocaleString()} đ</span>,
    },
    {
      key: "createdAt",
      label: "Ngày tạo",
      sortable: true,
      filterConfig: {
        type: "date-range",
        paramKey: "created",
        fromParamKey: "createdFrom",
        toParamKey: "createdTo",
      },
      render: (item) => <span>{new Date(item.createdAt).toLocaleDateString("vi-VN")}</span>,
    },
  ], []);

  // 3. Gọi API với các tham số đã trích xuất sạch
  const { data, isLoading } = useQueryHook({
    page,
    size: pageSize,
    sortBy: sort?.key,
    sortDir: sort?.direction,
    ...filters,
  });

  return (
    <AdminPageShell>
      <AdminPageShell.Header title="Quản lý dữ liệu" badge={`${data?.total ?? 0}`} />
      <AdminPageShell.Body>
        <AdminTable
          columns={columns}
          data={data?.items ?? []}
          isLoading={isLoading}
          rowKey="id"
          sort={sort}
          onSortChange={handleSortChange}
          columnFilters={filters}
          onColumnFilterChange={setFilter}
          onColumnFiltersChange={setFilters}      // <-- QUAN TRỌNG: Ngăn chặn ghi đè query URL
          onResetColumnFilters={resetFilters}
          pagination={{
            page,
            total: data?.total ?? 0,
            pageSize,
            onPageChange: setPage,
            onPageSizeChange: setPageSize,
          }}
        />
      </AdminPageShell.Body>
    </AdminPageShell>
  );
}
```

---

## 5. BẢNG TRA CỨU NHANH CHO LẬP TRÌNH VIÊN

| STT | Tên Danh Sách | Endpoint API | Quyền hạn (Permissions) | Sort Mặc định |
| :---: | :--- | :--- | :--- | :---: |
| 1 | **Sản phẩm** | `GET /api/v1/products` | Public / AllowAnonymous | `created desc` |
| 2 | **Đơn hàng** | `GET /api/v1/admin/orders` | `Permissions.Orders.View` | `created desc` |
| 3 | **Biến thể SKU** | `GET /api/v1/admin/skus` | `Permissions.Products.View` | `id desc` |
| 4 | **Thương hiệu** | `GET /api/v1/brands` | Public / AllowAnonymous | `created desc` |
| 5 | **Danh mục** | `GET /api/v1/categories` | Public / AllowAnonymous | `created desc` |
| 6 | **Bộ sưu tập** | `GET /api/v1/collections` | Public / AllowAnonymous | `created desc` |
| 7 | **Thuộc tính** | `GET /api/v1/attributes` | Public / AllowAnonymous | `created desc` |
| 8 | **Khuyến mãi** | `GET /api/v1/promotions` | Public / Admin | `id desc` |
| 9 | **Người dùng** | `GET /api/v1/admin/users` | `Permissions.Users.View` | `created desc` |
| 10 | **Đánh giá** | `GET /api/v1/admin/reviews` | Authorized | `created desc` |
| 11 | **Giỏ hàng bỏ rơi**| `GET /api/v1/admin/abandoned-carts`| `Permissions.Users.View` | `activity desc` |
| 12 | **Banner (Hero Slides)**| `GET /api/v1/hero-slides` | Public / AllowAnonymous | `sortorder asc` |
| 13 | **CRM Tickets** | `GET /api/v1/admin/tickets` | `Permissions.Users.View` | `created desc` |

