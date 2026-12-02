using ECommerce_Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommerce_Application.Common.Extensions
{
    public static class EnumExtensions
    {
        public static string ToOrderStatusText(this byte status)
            => Enum.GetName(typeof(OrderStatus), status) ?? "Unknown";

        public static string ToOrderStatusText(this OrderStatus status)
      => Enum.GetName(typeof(OrderStatus), status) ?? "Unknown";

        public static string ToPaymentStatusText(this byte status)
            => Enum.GetName(typeof(PaymentStatus), status) ?? "Unknown";

        public static string ToPaymentStatusText(this PaymentStatus status)
       => Enum.GetName(typeof(PaymentStatus), status) ?? "Unknown";

        public static string ToShipmentStatusText(this byte status)
            => Enum.GetName(typeof(ShipmentStatus), status) ?? "Unknown";

        public static string ToShipmentStatusText(this ShipmentStatus status)
            => Enum.GetName(typeof(ShipmentStatus), status) ?? "Unknown";

        public static Dictionary<string, string> GetOrderStatusDictionary()
        {
            return Enum.GetValues(typeof(OrderStatus))
                       .Cast<OrderStatus>()
                       .ToDictionary(
                           status => status.ToString(),
                           status => status.ToOrderStatusText());
        }

        public static Dictionary<string, string> GetPaymentStatusDictionary()
        {
            return Enum.GetValues(typeof(PaymentStatus))
                       .Cast<PaymentStatus>()
                       .ToDictionary(
                           status => status.ToString(),
                           status => status.ToPaymentStatusText());
        }

        public static Dictionary<string, string> GetShipmentStatusDictionary()
        {
            return Enum.GetValues(typeof(ShipmentStatus))
                       .Cast<ShipmentStatus>()
                       .ToDictionary(
                           status => status.ToString(),
                           status => status.ToShipmentStatusText());
        }
    }
}
