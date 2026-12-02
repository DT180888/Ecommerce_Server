using Microsoft.AspNetCore.Routing;

namespace ECommerce_API.Common.Abstractions
{
    public interface IEndpoint
    {
        void MapEndpoint(IEndpointRouteBuilder app);
    }
}
