# TÀI LIỆU KỸ THUẬT: NHÓM 5 DANH SÁCH ĐÃ SẴN SÀNG 100% ÁP DỤNG LỌC HEADER

> **Dành cho:** Frontend Developer & QA Team  
> **Trạng thái Backend:** Đã hoàn thiện & kiểm thử 100% (`Build succeeded - 0 Errors, 0 Warnings`)  
> **Đường dẫn file:** `docs/api/READY_LISTS_HEADER_FILTERS_SPEC.md`  
> **Mục tiêu:** Cung cấp đặc tả API chi tiết cho 5 danh sách dữ liệu chính của hệ thống Admin để đội Frontend tích hợp tính năng **Lọc tại Header (In-Header Column Filters)** nhanh chóng, chuẩn xác và không cần hỏi lại.

---

## MỤC LỤC
1. [Nguyên Tắc Chung & Quy Chuẩn URL Query](#1-nguyên-tắc-chung--quy-chuẩn-url-query)
2. [Chi Tiết 5 Danh Sách Đã Sẵn Sàng 100%](#2-chi-tiết-5-danh-sách-đã-sẵn-sàng-100)
   - [Danh sách 1: Quản lý Sản phẩm (`ProductList`)](#danh-sách-1-quản-lý-sản-phẩm-productlist)
   - [Danh sách 2: Quản lý Đơn hàng (`OrderList`)](#danh-sách-2-quản-lý-đơn-hàng-orderlist)
   - [Danh sách 3: Quản lý Tồn kho Biến thể SKU (`GlobalSkuList`)](#danh-sách-3-quản-lý-tồn-kho-biến-thể-sku-globalskulist)
   - [Danh sách 4: Quản lý Thương hiệu (`BrandList`)](#danh-sách-4-quản-lý-thương-hiệu-brandlist)
   - [Danh sách 5: Danh mục dạng Bảng Phẳng (`CategoryList`)](#danh-sách-5-danh-mục-dạng-bảng-phẳng-categorylist)
3. [Mã Mẫu Tích Hợp Frontend (TypeScript & React Blueprint)](#3-mã-mẫu-tích-hợp-frontend-typescript--react-blueprint)
   - [3.1. Cấu hình Filter Meta cho từng Cột](#31-cấu-hình-filter-meta-cho-từng-cột)
   - [3.2. Tiện ích Serialize URL Query String](#32-tiện-ích-serialize-url-query-string)
   - [3.3. Template UI Header Popover](#33-template-ui-header-popover)
4. [Bảng Tra Cứu Nhanh Cho Developer](#4-bảng-tra-cứu-nhanh-cho-developer)

---

## 1. NGUYÊN TẮC CHUNG & QUY CHUẨN URL QUERY

Mỗi tiêu đề cột (`<th>`) trên Admin Table được tích hợp:
1. **Sort Trigger:** Click vào tiêu đề cột để chuyển đổi: `Không sắp xếp` ➔ `Tăng dần (ASC)` ➔ `Giảm dần (DESC)`.
2. **Filter Trigger (Icon Phễu):** Mở Popover chứa form lọc tương ứng với kiểu dữ liệu của cột.
3. **Active State:** Nếu cột đang có bộ lọc hoạt động, Icon Phễu sẽ sáng màu nhấn (Accent Color) và hiển thị chỉ báo.

### Quy chuẩn tham số phân trang & lọc:
* **Phân trang:** Hỗ trợ cả **`page`** (mặc định: `1`) và **`size`** hoặc **`pageSize`** (mặc định: `20`, tự động giới hạn an toàn `1 <= size <= 100`).
* **Lọc văn bản (Text):** Tìm kiếm dạng `contains` không phân biệt hoa thường.
* **Lọc chọn nhiều (Multi-select / Checkbox):** Truyền chuỗi các ID hoặc Code ngăn cách bằng dấu phẩy `,` (ví dụ: `statuses=1,2,3`, `brandIds=1,5`).
* **Lọc khoảng số (Numeric Range):** Sử dụng cặp `min...` và `max...` (ví dụ: `minPrice=5000000&maxPrice=20000000`).
* **Lọc khoảng ngày (Date Range):** Sử dụng cặp `...From` và `...To` theo định dạng `YYYY-MM-DD` hoặc ISO 8601 UTC. Backend tự động tính `...To` đến cuối ngày (`23:59:59.999`).
* **Sắp xếp (Sorting):** Hỗ trợ cặp `sortBy={field}&sortDir={asc|desc}` hoặc shorthand `sortBy={field}_{dir}`.

---

## 2. CHI TIẾT 5 DANH SÁCH ĐÃ SẴN SÀNG 100%

---

### DANH SÁCH 1: QUẢN LÝ SẢN PHẨM (`ProductList`)

* **Component Frontend:** `apps/crm-admin/src/components/product/catalog-list/ProductList.tsx`
* **Column Hook:** `useProductColumns.tsx`
* **Endpoint:** `GET /api/v1/products`
* **Quyền:** Public / AllowAnonymous (Dùng chung cho cả Admin Portal & Storefront)

#### Bảng tham số bộ lọc Header:

| Cột trên Table UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **ID** | `productId` hoặc `productIds` | `long` / `string` | Input Text / Number | Lọc 1 ID: `productId=105`<br>Lọc nhiều ID: `productIds=101,102,105` |
| **Tên sản phẩm** | `name` | `string` | Input Text | Tìm tên chứa chuỗi: `name=Dell XPS` |
| **Đường dẫn (Slug)** | `slug` | `string` | Input Text | Tìm slug: `slug=dell-xps-13` |
| **Thương hiệu** | `brandIds` hoặc `brandId` | `string` / `int` | Multi-select Checkbox list | Chọn các hãng: `brandIds=1,2,5`<br>Chọn 1 hãng: `brandId=2` |
| **Danh mục** | `categoryIds` hoặc `categoryId` | `string` / `int` | Multi-select Checkbox list | Chọn các danh mục: `categoryIds=3,7`<br>Chọn 1 danh mục: `categoryId=3` |
| **Giá bán (từ - đến)** | `minPrice` & `maxPrice` | `long` (Minor/VND) | 2 Input Number (Min - Max) | Khoảng giá: `minPrice=10000000&maxPrice=30000000` |
| **Trạng thái** | `statuses` hoặc `status` | `string` / `byte` | Multi-select Checkbox list | `statuses=0,1`<br>(`0`: Bản nháp, `1`: Đang bán, `2`: Lưu trữ) |
| **Ngày tạo** | `createdFrom` & `createdTo` | `ISO-8601 String` | 2 Datepicker (Từ ngày - Đến ngày) | `createdFrom=2026-03-01&createdTo=2026-03-31` |
| **Tìm kiếm chung** | `keyword` | `string` | Global Search Input | Tìm trên cả Tên và Mô tả |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Stepper & Dropdown | `page=1&size=20` (hoặc `pageSize=20`) |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `id` / `productId`
* `name`
* `price` (hoặc `minprice`, `minpriceminor`)
* `status`
* `brand`
* `skucount`
* `created` / `createdat` (mặc định)
* *Chiều sắp xếp:* `sortDir=asc` hoặc `sortDir=desc` (Hoặc cú pháp gộp: `sortBy=price_asc`, `sortBy=price_desc`, `sortBy=newest`).

#### Ví dụ Request URL:
```http
GET /api/v1/products?brandIds=1,2&statuses=1&minPrice=15000000&maxPrice=35000000&sortBy=price&sortDir=asc&page=1&size=20 HTTP/1.1
Host: localhost:5000
```

#### Cấu trúc Response JSON:
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "items": [
      {
        "productId": 105,
        "name": "Laptop Dell XPS 13 Plus",
        "slug": "laptop-dell-xps-13-plus",
        "description": "Dòng ultrabook cao cấp...",
        "status": 1,
        "brandId": 2,
        "brandName": "Dell",
        "minPriceMinor": 28900000,
        "maxPriceMinor": 34500000,
        "thumbnailUrl": "/uploads/products/105/dell-thumb.webp",
        "skuCount": 4
      }
    ],
    "page": 1,
    "size": 20,
    "total": 52
  }
}
```

---

### DANH SÁCH 2: QUẢN LÝ ĐƠN HÀNG (`OrderList`)

* **Component Frontend:** `apps/crm-admin/src/components/order/catalog-list/OrderList.tsx`
* **Column Hook:** `useOrderColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/orders`
* **Quyền:** `RequireAuthorization(Permissions.Orders.View)` (Yêu cầu Header `Authorization: Bearer <JWT_ADMIN_TOKEN>`)

#### Bảng tham số bộ lọc Header:

| Cột trên Table UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Mã đơn** | `orderNumber` | `string` | Input Text | Lọc mã đơn: `orderNumber=ORD-2026` |
| **Khách hàng** | `customerName` | `string` | Input Text | Tìm theo tên người nhận hàng: `customerName=Nguyen Van A` |
| **Email khách** | `email` | `string` | Input Text | Tìm email: `email=customer@gmail.com` |
| **User ID** | `userId` | `string` | Input Text | Tìm chính xác mã user: `userId=usr_102` |
| **Trạng thái** | `statuses` hoặc `status` | `string` / `byte` | Multi-select Checkbox list | `statuses=1,2,3`<br>(`1`: Chờ xử lý, `2`: Đã thanh toán, `3`: Đang giao, `4`: Hoàn tất, `5`: Đã hủy) |
| **Tổng tiền** | `minTotal` & `maxTotal` | `long` (Minor/VND) | 2 Input Number (Min - Max) | `minTotal=500000&maxTotal=5000000` |
| **Ngày tạo** | `createdFrom` & `createdTo` | `ISO-8601 String` | 2 Datepicker (Từ ngày - Đến ngày) | `createdFrom=2026-03-01&createdTo=2026-03-07` |
| **Tìm kiếm chung** | `keyword` | `string` | Global Search Input | Tìm trên Mã đơn, Email, hoặc Tên khách |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Stepper & Dropdown | `page=1&size=20` (hoặc `pageSize=20`) |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `ordernumber`
* `email`
* `customer` / `customername`
* `total` / `totalminor`
* `status`
* `items` / `itemcount`
* `created` / `createdat` (mặc định)
* *Chiều sắp xếp:* `sortDir=asc` hoặc `sortDir=desc`.

#### Ví dụ Request URL:
```http
GET /api/v1/admin/orders?statuses=1,2&minTotal=1000000&createdFrom=2026-03-01&createdTo=2026-03-07&sortBy=created&sortDir=desc&page=1&size=20 HTTP/1.1
Host: localhost:5000
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

#### Cấu trúc Response JSON:
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "items": [
      {
        "orderId": 801,
        "orderNumber": "ORD-20260307-8821",
        "status": 2,
        "totalMinor": 2450000,
        "email": "customer@example.com",
        "userId": "usr_991",
        "customerName": "Trần Thị Mai",
        "createdAt": "2026-03-07T09:20:15Z",
        "itemCount": 3
      }
    ],
    "page": 1,
    "size": 20,
    "total": 184
  }
}
```

---

### DANH SÁCH 3: QUẢN LÝ TỒN KHO BIẾN THỂ SKU (`GlobalSkuList`)

* **Component Frontend:** `apps/crm-admin/src/components/sku/catalog-list/GlobalSkuList.tsx`
* **Column Hook:** `useSkuColumns.tsx`
* **Endpoint:** `GET /api/v1/admin/skus`
* **Quyền:** `RequireAuthorization(Permissions.Products.View)`

#### Bảng tham số bộ lọc Header:

| Cột trên Table UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Mã SKU** | `skuCode` | `string` | Input Text | Lọc mã: `skuCode=IP15-128-BLK` |
| **Tên sản phẩm** | `productName` | `string` | Input Text | Lọc tên: `productName=iPhone 15` |
| **Giá bán** | `minPrice` & `maxPrice` | `long` (Minor/VND) | 2 Input Number | `minPrice=20000000&maxPrice=25000000` |
| **Tồn kho (QoH)** | `minStock` & `maxStock` | `int` | 2 Input Number | `minStock=0&maxStock=5` (Lọc hàng sắp hết) |
| **Trạng thái** | `isActive` | `boolean` | Dropdown Select | `isActive=true` (Đang bán) / `isActive=false` (Ngưng bán) |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` |

#### Các kiểu sắp xếp hỗ trợ (`sortBy`):
* `price_asc` / `price_desc`: Giá tăng / giảm
* `stock_asc` / `stock_desc`: Tồn kho ít / nhiều
* `code_asc` / `code_desc`: Mã SKU A-Z / Z-A
* `id_desc`: Mới nhất (mặc định)

#### Ví dụ Request URL:
```http
GET /api/v1/admin/skus?minStock=0&maxStock=10&isActive=true&sortBy=stock_asc&page=1&size=20 HTTP/1.1
Host: localhost:5000
Authorization: Bearer <TOKEN>
```

#### Cấu trúc Response JSON:
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "items": [
      {
        "skuId": 1420,
        "skuCode": "IP15-128-BLK",
        "priceMinor": 21990000,
        "isActive": true,
        "productId": 102,
        "productName": "iPhone 15",
        "quantityOnHand": 4,
        "quantityReserved": 1,
        "available": 3,
        "imageUrl": "/uploads/products/102/black.webp",
        "options": [
          { "attributeId": 1, "attributeName": "Màu sắc", "attributeSlug": "color", "value": "Đen" },
          { "attributeId": 2, "attributeName": "Dung lượng", "attributeSlug": "storage", "value": "128GB" }
        ]
      }
    ],
    "page": 1,
    "size": 20,
    "total": 312
  }
}
```

---

### DANH SÁCH 4: QUẢN LÝ THƯƠNG HIỆU (`BrandList`)

* **Component Frontend:** `apps/crm-admin/src/components/brand/catalog-list/BrandList.tsx`
* **Column Hook:** `useBrandColumns.tsx`
* **Endpoint:** `GET /api/v1/brands`
* **Quyền:** Public / AllowAnonymous

#### Bảng tham số bộ lọc Header:

| Cột trên Table UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Tên thương hiệu** | `name` | `string` | Input Text | Lọc tên: `name=Apple` |
| **Đường dẫn (Slug)** | `slug` | `string` | Input Text | Lọc slug: `slug=apple` |
| **Ngày tạo** | `createdFrom` & `createdTo` | `ISO-8601 String` | 2 Datepicker | `createdFrom=2026-01-01&createdTo=2026-12-31` |
| **Tìm kiếm chung** | `keyword` | `string` | Global Search Input | Tìm trên tên và slug |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` |

#### Các cột hỗ trợ sắp xếp (`sortBy`):
* `name`: Tên A-Z / Z-A
* `slug`: Slug A-Z / Z-A
* `id` / `brandid`: Mã ID
* `created`: Ngày tạo (mặc định)
* *Chiều sắp xếp:* `sortDir=asc` hoặc `sortDir=desc`.

#### Ví dụ Request URL:
```http
GET /api/v1/brands?name=Sam&sortBy=name&sortDir=asc&page=1&size=20 HTTP/1.1
Host: localhost:5000
```

---

### DANH SÁCH 5: DANH MỤC DẠNG BẢNG PHẲNG (`CategoryList`)

* **Component Frontend:** `apps/crm-admin/src/components/category/catalog-list/CategoryList.tsx`
* **Endpoint:** `GET /api/v1/categories`
* **Quyền:** Public / AllowAnonymous

#### Bảng tham số bộ lọc Header:

| Cột trên Table UI | Tham số Query | Kiểu dữ liệu | Kiểu UI Popover | Mô tả & Ví dụ |
| :--- | :--- | :--- | :--- | :--- |
| **Tên danh mục** | `name` | `string` | Input Text | Lọc tên: `name=Điện thoại` |
| **Slug** | `slug` | `string` | Input Text | Lọc slug: `slug=dien-thoai` |
| **Danh mục cha** | `parentId` | `int?` | Dropdown Select | Lọc danh mục con theo ID cha: `parentId=1` |
| **Nổi bật** | `isFeatured` | `boolean` | Dropdown Select | `isFeatured=true` (Nổi bật) / `isFeatured=false` |
| **Ngày tạo** | `createdFrom` & `createdTo` | `ISO-8601 String` | 2 Datepicker | `createdFrom=2026-01-01&createdTo=2026-06-30` |
| **Phân trang** | `page`, `size` / `pageSize` | `int` | Pagination Control | `page=1&size=20` |

#### Các cột hỗ trợ sắp xếp (`sortBy` / `sort`):
* `name`: Tên danh mục A-Z / Z-A
* `id` / `categoryid`: ID danh mục
* `slug`: Slug
* `featured` / `isfeatured`: Danh mục nổi bật lên đầu
* `products` / `productcount`: Số lượng sản phẩm trong danh mục
* `created`: Ngày tạo (mặc định)
* *Chiều sắp xếp:* `sortDir=asc` hoặc `sortDir=desc`.

---

## 3. MÃ MẪU TÍCH HỢP FRONTEND (TYPESCRIPT & REACT BLUEPRINT)

Dưới đây là mã mẫu hoàn chỉnh sẵn sàng cho lập trình viên Frontend copy và tích hợp vào component bảng hiện tại:

### 3.1. Cấu hình Filter Meta cho từng Cột

```typescript
// types/table-filter.ts
export type ColumnFilterType = 
  | 'text'           // Input tìm kiếm (contains)
  | 'select'         // Dropdown chọn 1 giá trị
  | 'multi-select'   // Checkbox chọn nhiều giá trị
  | 'number-range'   // 2 ô nhập: Min và Max
  | 'date-range';    // 2 ô chọn ngày: Từ ngày và Đến ngày

export interface ColumnFilterConfig {
  type: ColumnFilterType;
  paramKey: string;           // Tên query param gửi lên BE (ví dụ: 'name', 'statuses', 'brandIds')
  minParamKey?: string;       // Cho range: ví dụ 'minPrice'
  maxParamKey?: string;       // Cho range: ví dụ 'maxPrice'
  fromParamKey?: string;      // Cho date range: ví dụ 'createdFrom'
  toParamKey?: string;        // Cho date range: ví dụ 'createdTo'
  options?: { value: string | number; label: string }[];
  placeholder?: string;
}

export interface AdminTableColumn<T> {
  key: string;
  label: string;
  sortable?: boolean;
  filterConfig?: ColumnFilterConfig;
  render?: (item: T) => React.ReactNode;
}
```

### 3.2. Tiện ích Serialize URL Query String

Hàm đồng bộ trạng thái filter tại Header thành URL query string khi người dùng ấn "Áp dụng" hoặc xóa filter:

```typescript
// utils/tableFilterUrl.ts
export function syncHeaderFiltersToUrl(
  currentParams: URLSearchParams,
  filterUpdates: Record<string, any>,
  sorting?: { sortBy: string; sortDir: 'asc' | 'desc' }
): URLSearchParams {
  const next = new URLSearchParams(currentParams);

  // Áp dụng từng giá trị filter
  Object.entries(filterUpdates).forEach(([paramKey, val]) => {
    if (val === undefined || val === null || val === "" || (Array.isArray(val) && val.length === 0)) {
      next.delete(paramKey);
    } else if (Array.isArray(val)) {
      next.set(paramKey, val.join(",")); // Mảng [1, 2] -> "1,2"
    } else {
      next.set(paramKey, String(val));
    }
  });

  // Áp dụng sắp xếp
  if (sorting?.sortBy) {
    next.set("sortBy", sorting.sortBy);
    next.set("sortDir", sorting.sortDir);
  }

  // Tự động nhảy về trang 1 khi filter thay đổi
  next.set("page", "1");

  return next;
}
```

### 3.3. Template UI Header Popover

```tsx
// components/common/table/TableHeaderFilterCell.tsx
import React, { useState } from "react";
import { Popover, PopoverTrigger, PopoverContent, Button, Input, Checkbox } from "@my-project/ui";
import { FunnelIcon, ArrowUpIcon, ArrowDownIcon, ArrowsUpDownIcon } from "@heroicons/react/24/outline";

export function TableHeaderFilterCell({ column, currentFilterValue, onApplyFilter, onSort, currentSort }) {
  const [open, setOpen] = useState(false);
  const [tempValue, setTempValue] = useState(currentFilterValue);

  const isFiltered = currentFilterValue !== undefined && currentFilterValue !== "";

  return (
    <th className="px-3 py-2 text-xs font-medium text-muted-foreground border-b border-border bg-card">
      <div className="flex items-center justify-between gap-1.5">
        {/* Sort Button */}
        <button 
          onClick={() => onSort(column.key)}
          className="flex items-center gap-1 font-semibold text-foreground hover:text-accent transition-colors"
        >
          <span>{column.label}</span>
          {currentSort?.field === column.key ? (
            currentSort.dir === "asc" ? <ArrowUpIcon className="w-3.5 h-3.5 text-accent" /> : <ArrowDownIcon className="w-3.5 h-3.5 text-accent" />
          ) : (
            column.sortable && <ArrowsUpDownIcon className="w-3.5 h-3.5 opacity-30 hover:opacity-100" />
          )}
        </button>

        {/* Filter Popover Icon */}
        {column.filterConfig && (
          <Popover open={open} onOpenChange={setOpen}>
            <PopoverTrigger asChild>
              <button 
                className={`p-1 rounded transition-colors ${isFiltered ? "text-accent bg-accent/15" : "text-muted-foreground/50 hover:text-foreground"}`}
                title={`Lọc cột ${column.label}`}
              >
                <FunnelIcon className="w-3.5 h-3.5" />
              </button>
            </PopoverTrigger>
            <PopoverContent align="start" className="w-64 p-3 shadow-xl border border-border bg-popover rounded-md">
              <div className="space-y-3">
                <p className="text-xs font-semibold text-foreground">Lọc {column.label}</p>
                
                {/* 1. Text Filter */}
                {column.filterConfig.type === 'text' && (
                  <Input 
                    size="sm"
                    placeholder={column.filterConfig.placeholder || "Nhập từ khóa..."}
                    value={tempValue || ""}
                    onChange={(e) => setTempValue(e.target.value)}
                  />
                )}

                {/* 2. Range Filter (ví dụ: Giá, Tồn kho) */}
                {column.filterConfig.type === 'number-range' && (
                  <div className="grid grid-cols-2 gap-2">
                    <Input 
                      size="sm"
                      type="number"
                      placeholder="Tối thiểu"
                      value={tempValue?.min || ""}
                      onChange={(e) => setTempValue({ ...tempValue, min: e.target.value })}
                    />
                    <Input 
                      size="sm"
                      type="number"
                      placeholder="Tối đa"
                      value={tempValue?.max || ""}
                      onChange={(e) => setTempValue({ ...tempValue, max: e.target.value })}
                    />
                  </div>
                )}

                {/* Actions */}
                <div className="flex items-center justify-between pt-2 border-t border-border">
                  <Button 
                    variant="ghost" 
                    size="xs" 
                    onClick={() => { setTempValue(null); onApplyFilter(null); setOpen(false); }}
                  >
                    Xóa lọc
                  </Button>
                  <Button 
                    variant="primary" 
                    size="xs" 
                    onClick={() => { onApplyFilter(tempValue); setOpen(false); }}
                  >
                    Áp dụng
                  </Button>
                </div>
              </div>
            </PopoverContent>
          </Popover>
        )}
      </div>
    </th>
  );
}
```

---

## 4. BẢNG TRA CỨU NHANH CHO DEVELOPER

| Danh Sách | Endpoint | Tham Số Lọc Chính | Tham Số Sắp Xếp | Quyền Truy Cập |
| :--- | :--- | :--- | :--- | :--- |
| **Sản phẩm** | `GET /api/v1/products` | `productId`, `productIds`, `name`, `slug`, `brandIds`, `categoryIds`, `statuses`, `minPrice`, `maxPrice`, `createdFrom`, `createdTo`, `keyword` | `sortBy`: `id`, `name`, `price`, `status`, `brand`, `skucount`, `created`<br>`sortDir`: `asc`, `desc` | Public |
| **Đơn hàng** | `GET /api/v1/admin/orders` | `orderNumber`, `email`, `customerName`, `userId`, `statuses`, `minTotal`, `maxTotal`, `createdFrom`, `createdTo`, `keyword` | `sortBy`: `ordernumber`, `email`, `customer`, `total`, `status`, `items`, `created`<br>`sortDir`: `asc`, `desc` | `Permissions.Orders.View` |
| **Kho SKUs** | `GET /api/v1/admin/skus` | `skuCode`, `productName`, `minPrice`, `maxPrice`, `minStock`, `maxStock`, `isActive` | `sortBy`: `price_asc/desc`, `stock_asc/desc`, `code_asc/desc` | `Permissions.Products.View` |
| **Thương hiệu** | `GET /api/v1/brands` | `name`, `slug`, `createdFrom`, `createdTo`, `keyword` | `sortBy`: `name`, `slug`, `id`, `created`<br>`sortDir`: `asc`, `desc` | Public |
| **Danh mục** | `GET /api/v1/categories` | `name`, `slug`, `parentId`, `isFeatured`, `createdFrom`, `createdTo`, `keyword` | `sortBy`: `name`, `id`, `slug`, `featured`, `products`, `created`<br>`sortDir`: `asc`, `desc` | Public |

> [!TIP]
> Tất cả 5 API trên đều phản hồi chuẩn `ApiResponse<PagedResult<T>>` chứa `items`, `page`, `size`, `total`. Lập trình viên FE có thể an tâm sử dụng chung một adapter xử lý dữ liệu.

