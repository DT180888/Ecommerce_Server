using System.Collections.Generic;

namespace ECommerce_API.Modules.Ordering.Features.Reports.Common
{
    public sealed record PagedReportResponse<T>(
        IReadOnlyList<T> Items,
        int Page,
        int PageSize,
        long Total
    );
}

