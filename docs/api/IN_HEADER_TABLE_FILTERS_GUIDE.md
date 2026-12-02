# Hướng Dẫn Tích Hợp Bộ Lọc Header Bảng Dữ Liệu (In-Header Column Filters)

> **Dành cho:** Frontend Developers & Backend Engineers  
> **Phiên bản API:** ECommerce REST API v1  
> **Cập nhật:** 2026-11-07  
> **Tài liệu tham chiếu:** [Admin Architecture & Data View Specifications]

---

## 1. Tổng Quan Kiến Trúc & Triết Lý Thiết Kế (Hướng 2)

**In-Header Column Filtering (Bộ lọc trực tiếp tại tiêu đề cột)** là mô hình trải nghiệm dữ liệu chuyên nghiệp (tương tự **Excel**, **AG Grid**, **TanStack Table**, **Ant Design Table**). 

Mỗi tiêu đề cột (`<th>`) trên giao diện Admin Table sẽ tích hợp trực tiếp:
1. **Sắp xếp linh hoạt (Sort Trigger):** Click vào tiêu đề hoặc icon mũi tên để chuyển trạng thái `None` ➔ `ASC` ➔ `DESC`.
2. **Nút kích hoạt bộ lọc (Filter Icon & Popover):** Click icon bộ lọc (hình chiếc phễu) để mở Popover lọc dữ liệu theo kiểu dữ liệu đặc thù của cột đó:
   - **Cột Văn bản (Text):** Tìm kiếm tương đối / chứa chuỗi (`contains`).
   - **Cột Danh mục / Enum (Multi-select / Checkbox list):** Chọn 1 hoặc nhiều giá trị (ngăn cách bằng dấu phẩy `,`).
   - **Cột Khoảng số (Numeric Range):** Lọc theo khoảng giá trị tối thiểu / tối đa (`min` / `max`).
   - **Cột Khoảng thời gian (Date Range):** Lọc theo ngày bắt đầu / ngày kết thúc (`from` / `to`).
3. **Chỉ báo trạng thái (Active Indicator):** Khi cột có filter đang hoạt động, icon phễu sẽ sáng màu nổi bật (Accent Color) và hiển thị số lượng điều kiện đang lọc.

---

## 2. Quy Chuẩn Đồng Bộ URL Query Parameters Giữa FE & BE

Để đảm bảo hiệu năng và tính năng chia sẻ liên kết / F5 trang (Deep Linking), mọi trạng thái lọc và sắp xếp trên Header đều được phản ánh trực tiếp vào URL query string:

| Loại Cột | Định Dạng Query Param | Ví Dụ URL Query | Logic BE Xử Lý |
| :--- | :--- | :--- | :--- |
| **Văn bản** | `{field}={text}` | `name=iPhone` | `p.Name.Contains("iPhone")` |
| **Chọn đơn** | `{field}={value}` | `status=1` | `p.Status == 1` |
| **Chọn nhiều (Multi-select)** | `{field}s={val1,val2}` | `statuses=1,2,3` hoặc `brandIds=1,5` | `p.Status IN (1, 2, 3)` |
| **Khoảng số (Range)** | `min{Field}={min}&max{Field}={max}` | `minPrice=10000000&maxPrice=30000000` | `price >= min && price <= max` |
| **Khoảng ngày (Date Range)**| `{field}From={iso}&{field}To={iso}` | `createdFrom=2026-03-01&createdTo=2026-03-31` | `createdAt >= from && createdAt <= to (end of day)` |
| **Sắp xếp cột (Sorting)** | `sortBy={field}&sortDir={asc\|desc}` | `sortBy=price&sortDir=desc` | `src.OrderByDescending(...)` |
| **Sắp xếp gộp (Legacy/Shorthand)** | `sortBy={field}_{dir}` | `sortBy=price_desc`, `sortBy=newest` | Tự động phân tích và tương thích 100% |

---

## 3. Chi Tiết API Endpoints Đã Cập Nhật

### 3.1. Danh Sách Sản Phẩm: `GET /api/v1/products`

Dùng cho cả Admin Product Management Table và Storefront Catalog.

#### Danh sách Query Parameters:

| Tham số | Kiểu dữ liệu | Mô tả cột tương ứng | Ví dụ |
| :--- | :--- | :--- | :--- |
| `productId` | `long?` | Lọc chính xác theo Product ID | `productId=105` |
| `productIds` | `string?` | Lọc theo danh sách Product ID (phẩy) | `productIds=101,102,105` |
| `name` | `string?` | Lọc tiêu đề cột **Tên sản phẩm** | `name=MacBook Pro` |
| `slug` | `string?` | Lọc cột **Đường dẫn (Slug)** | `slug=macbook-pro` |
| `brandId` | `int?` | Lọc đơn theo Brand ID | `brandId=3` |
| `brandIds` | `string?` | Lọc nhiều theo cột **Thương hiệu** (checkbox list) | `brandIds=1,2,5` |
| `brandSlug` | `string?` | Lọc theo slug thương hiệu | `brandSlug=apple` |
| `categoryId` | `int?` | Lọc đơn theo Category ID | `categoryId=12` |
| `categoryIds` | `string?` | Lọc nhiều theo cột **Danh mục** (checkbox list) | `categoryIds=4,8,12` |
| `categorySlug`| `string?` | Lọc theo slug danh mục | `categorySlug=laptop` |
| `status` | `byte?` | Lọc đơn trạng thái (0: Nháp, 1: Xuất bản, 2: Lưu trữ) | `status=1` |
| `statuses` | `string?` | Lọc nhiều theo cột **Trạng thái** | `statuses=0,1` |
| `minPrice` | `long?` | Giá nhỏ nhất (Đơn vị: Minor/VND, cột **Giá**) | `minPrice=5000000` |
| `maxPrice` | `long?` | Giá lớn nhất (Đơn vị: Minor/VND, cột **Giá**) | `maxPrice=25000000` |
| `createdFrom`| `DateTime?` (ISO 8601)| Ngày bắt đầu tạo (cột **Ngày tạo**) | `createdFrom=2026-01-01` |
| `createdTo` | `DateTime?` (ISO 8601)| Ngày kết thúc tạo (cột **Ngày tạo**) | `createdTo=2026-03-31` |
| `keyword` | `string?` | Tìm kiếm chung toàn bảng (Name & Description) | `keyword=oled` |
| `collectionSlug`| `string?` | Lọc theo bộ sưu tập | `collectionSlug=hot-sale` |
| `attrs` | `string?` | Lọc biến thể thuộc tính | `attrs=color:Black,White\|ram:16GB` |
| `sortBy` | `string?` | Tên cột sắp xếp: `id`, `name`, `price`, `status`, `brand`, `skucount`, `created` (hoặc `price_asc`, `price_desc`, `newest`) | `sortBy=price` |
| `sortDir` | `string?` | Chiều sắp xếp: `asc` hoặc `desc` | `sortDir=asc` |
| `page` | `int?` | Trang hiện tại (Mặc định: 1, tự động Math.Max(1, page)) | `page=1` |
| `size` / `pageSize` | `int?` | Số bản ghi mỗi trang (Mặc định: 20, hỗ trợ cả `size` và `pageSize`, tự động giới hạn `1 <= size <= 100`) | `size=50` hoặc `pageSize=50` |

#### Ví dụ Request:
```http
GET /api/v1/products?brandIds=1,2&statuses=1&minPrice=10000000&maxPrice=30000000&sortBy=price&sortDir=asc&page=1&size=12 HTTP/1.1
Host: localhost:5000
```

#### Cấu trúc Response (`ApiResponse<PagedResponse<ProductDto>>`):
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "items": [
      {
        "productId": 105,
        "name": "Laptop Dell XPS 13",
        "slug": "laptop-dell-xps-13",
        "description": "Ultrabook cao cấp...",
        "status": 1,
        "brandId": 2,
        "brandName": "Dell",
        "minPriceMinor": 22000000,
        "maxPriceMinor": 28000000,
        "thumbnailUrl": "/uploads/products/105/thumb.webp",
        "skuCount": 3
      }
    ],
    "page": 1,
    "size": 12,
    "total": 48
  }
}
```

---

### 3.2. Danh Sách Đơn Hàng Admin: `GET /api/v1/admin/orders`

Endpoint quản lý đơn hàng với quyền `Permissions.Orders.View`.

#### Danh sách Query Parameters:

| Tham số | Kiểu dữ liệu | Mô tả cột tương ứng | Ví dụ |
| :--- | :--- | :--- | :--- |
| `orderNumber` | `string?` | Lọc cột **Mã đơn hàng** (chứa chuỗi) | `orderNumber=ORD-2026` |
| `email` | `string?` | Lọc theo **Email khách hàng** | `email=customer@gmail.com` |
| `customerName`| `string?` | Lọc cột **Tên người nhận / Khách hàng** | `customerName=Nguyen Van A` |
| `userId` | `string?` | Lọc chính xác theo User ID | `userId=usr_882` |
| `status` | `byte?` | Lọc đơn trạng thái đơn hàng | `status=1` |
| `statuses` | `string?` | Lọc nhiều theo cột **Trạng thái** (checkbox list) | `statuses=1,2,3` |
| `minTotal` | `long?` | Lọc cột **Tổng tiền** từ (Minor/VND) | `minTotal=500000` |
| `maxTotal` | `long?` | Lọc cột **Tổng tiền** đến (Minor/VND) | `maxTotal=5000000` |
| `createdFrom` | `DateTime?` | Lọc cột **Ngày tạo** từ ngày (ISO 8601) | `createdFrom=2026-03-01` |
| `createdTo` | `DateTime?` | Lọc cột **Ngày tạo** đến ngày (ISO 8601) | `createdTo=2026-03-31` |
| `keyword` | `string?` | Tìm kiếm chung (Mã đơn, Email, hoặc Tên khách) | `keyword=0988776655` |
| `sortBy` | `string?` | Tên cột sắp xếp: `ordernumber`, `email`, `customer`, `total`, `status`, `items`, `created` | `sortBy=total` |
| `sortDir` | `string?` | Chiều sắp xếp: `asc` hoặc `desc` | `sortDir=desc` |
| `page` | `int?` | Trang hiện tại (Mặc định: 1, tự động Math.Max(1, page)) | `page=1` |
| `size` / `pageSize` | `int?` | Số bản ghi mỗi trang (Mặc định: 20, hỗ trợ cả `size` và `pageSize`, tự động giới hạn `1 <= size <= 100`) | `size=50` hoặc `pageSize=50` |

#### Ví dụ Request:
```http
GET /api/v1/admin/orders?statuses=1,2&createdFrom=2026-03-01T00:00:00Z&createdTo=2026-03-07T23:59:59Z&minTotal=1000000&sortBy=created&sortDir=desc HTTP/1.1
Host: localhost:5000
Authorization: Bearer <ADMIN_JWT_TOKEN>
```

#### Cấu trúc Response:
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Success",
  "data": {
    "items": [
      {
        "orderId": 502,
        "orderNumber": "ORD-20260307-8821",
        "status": 2,
        "totalMinor": 1850000,
        "email": "customer@example.com",
        "userId": "usr_771",
        "customerName": "Nguyễn Văn An",
        "createdAt": "2026-03-07T08:15:30Z",
        "itemCount": 2
      }
    ],
    "page": 1,
    "size": 20,
    "total": 134
  }
}
```

---

### 3.3. Danh Sách Danh Mục: `GET /api/v1/categories`

| Tham số | Kiểu dữ liệu | Mô tả |
| :--- | :--- | :--- |
| `name` | `string?` | Lọc cột **Tên danh mục** |
| `slug` | `string?` | Lọc cột **Đường dẫn (Slug)** |
| `parentId` | `int?` | Lọc danh mục con theo ID cha |
| `isFeatured` | `bool?` | Lọc cột **Nổi bật** (`true`/`false`) |
| `createdFrom` / `createdTo` | `DateTime?` | Lọc theo khoảng ngày tạo |
| `sortBy` & `sortDir` | `string?` | Cột sắp xếp: `name`, `id`, `slug`, `featured`, `products`, `created` |

---

### 3.4. Danh Sách Thương Hiệu: `GET /api/v1/brands`

| Tham số | Kiểu dữ liệu | Mô tả |
| :--- | :--- | :--- |
| `name` | `string?` | Lọc cột **Tên thương hiệu** |
| `slug` | `string?` | Lọc cột **Slug** |
| `createdFrom` / `createdTo` | `DateTime?` | Lọc theo khoảng ngày tạo |
| `sortBy` & `sortDir` | `string?` | Cột sắp xếp: `name`, `slug`, `id`, `created` |

---

## 4. Hướng Dẫn Tích Hợp Frontend (Code Blueprint Cho Dev FE)

### 4.1. Định Nghĩa Cấu Hình Cột Cho Phép Lọc (Column Meta Type)

FE có thể mở rộng interface `AdminTableColumn<T>` với trường `filterConfig`:

```typescript
export type ColumnFilterType = 
  | 'text'          // Input text tìm kiếm (contains)
  | 'select'        // Dropdown chọn 1 giá trị
  | 'multi-select'   // Danh sách checkbox chọn nhiều giá trị
  | 'number-range'  // 2 ô nhập: Min và Max
  | 'date-range';   // 2 ô chọn ngày: Từ ngày và Đến ngày

export interface ColumnFilterConfig {
  type: ColumnFilterType;
  paramKey: string;           // Tên query param gửi lên BE (ví dụ: 'name', 'statuses', 'brandIds')
  minParamKey?: string;       // Cho range: ví dụ 'minPrice'
  maxParamKey?: string;       // Cho range: ví dụ 'maxPrice'
  fromParamKey?: string;      // Cho date range: ví dụ 'createdFrom'
  toParamKey?: string;        // Cho date range: ví dụ 'createdTo'
  options?: { value: string | number; label: string }[]; // Danh sách options cho select / multi-select
  placeholder?: string;
}

export interface AdminTableColumn<T> {
  key: string;
  label: string;
  sortable?: boolean;
  filterConfig?: ColumnFilterConfig;
  render?: (item: T) => React.ReactNode;
  // ... các thuộc tính giao diện khác
}
```

### 4.2. Khai Báo Cột Mẫu Cho Product List (`useProductColumns.tsx`)

```typescript
export const PRODUCT_COLUMNS: AdminTableColumn<ProductCard>[] = [
  {
    key: "productId",
    label: "ID",
    sortable: true,
    filterConfig: {
      type: "text",
      paramKey: "productId",
      placeholder: "Nhập ID...",
    },
  },
  {
    key: "name",
    label: "Tên sản phẩm",
    sortable: true,
    filterConfig: {
      type: "text",
      paramKey: "name",
      placeholder: "Tìm tên sản phẩm...",
    },
  },
  {
    key: "brandId",
    label: "Thương hiệu",
    sortable: true,
    filterConfig: {
      type: "multi-select",
      paramKey: "brandIds",
      options: [
        { value: 1, label: "Apple" },
        { value: 2, label: "Samsung" },
        { value: 3, label: "Dell" },
      ],
    },
  },
  {
    key: "minPriceMinor",
    label: "Giá bán",
    sortable: true,
    filterConfig: {
      type: "number-range",
      paramKey: "price",
      minParamKey: "minPrice",
      maxParamKey: "maxPrice",
      placeholder: "Khoảng giá VND",
    },
  },
  {
    key: "status",
    label: "Trạng thái",
    sortable: true,
    filterConfig: {
      type: "multi-select",
      paramKey: "statuses",
      options: [
        { value: 0, label: "Bản nháp" },
        { value: 1, label: "Đang bán" },
        { value: 2, label: "Lưu trữ" },
      ],
    },
  },
];
```

### 4.3. Tiện Ích Serialize Filter Sang URL SearchParams

Hàm chuyển đổi trạng thái filter tại Header thành URL query string:

```typescript
export function syncFiltersToUrl(
  currentParams: URLSearchParams,
  activeFilters: Record<string, any>,
  sorting?: { sortBy: string; sortDir: 'asc' | 'desc' }
): URLSearchParams {
  const next = new URLSearchParams(currentParams);

  // Cập nhật các bộ lọc cột
  Object.entries(activeFilters).forEach(([paramKey, value]) => {
    if (value === undefined || value === null || value === "" || (Array.isArray(value) && value.length === 0)) {
      next.delete(paramKey);
    } else if (Array.isArray(value)) {
      next.set(paramKey, value.join(",")); // Biến mảng [1, 2] thành "1,2"
    } else {
      next.set(paramKey, String(value));
    }
  });

  // Cập nhật sắp xếp
  if (sorting?.sortBy) {
    next.set("sortBy", sorting.sortBy);
    next.set("sortDir", sorting.sortDir);
  }

  // Đưa về trang 1 khi filter thay đổi
  next.set("page", "1");

  return next;
}
```

### 4.4. Cấu Trúc Render Header Cột (HTML / JSX Mockup)

Trong component Table Header (`TableHeader.tsx`):

```tsx
<th className="px-3 py-2 text-left font-medium text-xs text-muted-foreground border-b border-border">
  <div className="flex items-center justify-between gap-1.5">
    {/* 1. Tiêu đề + Sort Trigger */}
    <button 
      onClick={() => handleToggleSort(column.key)}
      className="flex items-center gap-1 font-semibold text-foreground hover:text-accent transition-colors"
    >
      <span>{column.label}</span>
      {sortDir === 'asc' && <ArrowUpIcon className="w-3.5 h-3.5 text-accent" />}
      {sortDir === 'desc' && <ArrowDownIcon className="w-3.5 h-3.5 text-accent" />}
      {!sortDir && <ArrowsUpDownIcon className="w-3.5 h-3.5 opacity-30 hover:opacity-100" />}
    </button>

    {/* 2. Filter Trigger Popover Icon */}
    {column.filterConfig && (
      <Popover>
        <PopoverTrigger asChild>
          <button 
            className={cn(
              "p-1 rounded hover:bg-muted transition-colors",
              isColumnFiltered ? "text-accent bg-accent/10" : "text-muted-foreground/60"
            )}
            title={`Lọc theo ${column.label}`}
          >
            <FunnelIcon className="w-3.5 h-3.5" />
          </button>
        </PopoverTrigger>
        <PopoverContent align="start" className="w-64 p-3 shadow-lg border border-border bg-card">
          {/* Render component form lọc tương ứng (Text, Multi-select, Range, v.v.) */}
          <ColumnFilterForm 
            config={column.filterConfig} 
            value={filterValues[column.filterConfig.paramKey]} 
            onApply={(val) => applyColumnFilter(column.filterConfig!.paramKey, val)} 
            onReset={() => resetColumnFilter(column.filterConfig!.paramKey)}
          />
        </PopoverContent>
      </Popover>
    )}
  </div>
</th>
```

---

## 5. Tổng Kết Kiểm Thử Backend (Backend Quality Assurance)

1. **Biên dịch:** Đã biên dịch toàn bộ solution `ECommerce_API.csproj` bằng .NET 8 SDK ➔ **0 Warnings, 0 Errors**.
2. **Khả năng tương thích ngược (Backward Compatibility):** 
   - Vẫn hỗ trợ trọn vẹn các tham số tìm kiếm cũ (`keyword`, `categorySlug`, `brandSlug`, `attrs`, `sortBy=newest`, `sortBy=price_desc`).
   - Khách hàng Storefront và Admin Portal hiện tại không bị ảnh hưởng (Zero Breaking Changes).
3. **Hiệu năng cơ sở dữ liệu:**
   - Tất cả các biểu thức lọc (`Where`, `OrderBy`, `Skip`, `Take`) được EF Core dịch thẳng thành câu lệnh SQL Native `WHERE ... AND ... ORDER BY ... OFFSET ... FETCH NEXT ...` phía database SQL Server.
   - Không bị vấn đề Client-Side Evaluation hay tải dư thừa bản ghi vào RAM.

