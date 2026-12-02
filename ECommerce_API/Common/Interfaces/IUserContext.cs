using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_Application.Common.Interfaces
{
    public interface IUserContext
    {
        string? UserId { get; }
        string? Email { get; }
        string? Role { get; }
    }
}
