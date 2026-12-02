using ECommerce_Application.Common.Interfaces;
using ECommerce_Domain.Entities;
using ECommerce_API.Common.Extensions;
using System;
using System.Linq;
using System.Text;

namespace ECommerce_API.Infrastructure.Services.Email
{
    [RegisterTransient]
    public class EmailTemplateService : IEmailTemplateService
    {
        public string BuildOrderConfirmationHtml(Order order)
        {
            var sb = new StringBuilder();

            var formattedTotal = (order.TotalMinor ?? 0).ToString("N0") + " ₫";
            var formattedSubtotal = order.SubtotalMinor.ToString("N0") + " ₫";
            var formattedShipping = order.ShippingMinor.ToString("N0") + " ₫";
            var formattedDiscount = order.DiscountMinor > 0 ? "-" + order.DiscountMinor.ToString("N0") + " ₫" : "0 ₫";

            var shipAddressStr = order.ShipToAddress != null
                ? $"{order.ShipToAddress.RecipientName} ({order.ShipToAddress.Phone})<br/>{order.ShipToAddress.Line1}{(string.IsNullOrEmpty(order.ShipToAddress.Line2) ? "" : ", " + order.ShipToAddress.Line2)}, {order.ShipToAddress.City}"
                : "Địa chỉ đã cập nhật trên hệ thống";

            sb.Append($@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'/>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'/>
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f4f6f9; margin: 0; padding: 20px; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; background: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 15px rgba(0,0,0,0.08); }}
        .header {{ background: linear-gradient(135deg, #d97706 0%, #b45309 100%); padding: 30px 20px; text-align: center; color: #ffffff; }}
        .header h1 {{ margin: 0; font-size: 24px; font-weight: 700; }}
        .header p {{ margin: 8px 0 0; opacity: 0.9; font-size: 14px; }}
        .content {{ padding: 25px 20px; }}
        .order-info {{ background-color: #fffbeb; border-radius: 8px; padding: 15px; margin-bottom: 20px; border-left: 4px solid #f59e0b; }}
        .order-info p {{ margin: 4px 0; font-size: 14px; }}
        .table {{ width: 100%; border-collapse: collapse; margin-top: 15px; }}
        .table th {{ background-color: #f1f5f9; color: #475569; text-align: left; padding: 10px; font-size: 13px; text-transform: uppercase; letter-spacing: 0.5px; }}
        .table td {{ padding: 12px 10px; border-bottom: 1px solid #e2e8f0; font-size: 14px; }}
        .address-box {{ background: #fafafa; border: 1px solid #eee; border-radius: 8px; padding: 15px; margin-top: 20px; font-size: 14px; }}
        .footer {{ text-align: center; padding: 20px; background: #f8fafc; font-size: 12px; color: #94a3b8; border-top: 1px solid #e2e8f0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Đơn hàng đã khởi tạo! ⏳</h1>
            <p>Vui lòng hoàn tất thanh toán để đơn hàng được xác nhận giao hàng</p>
        </div>
        <div class='content'>
            <div class='order-info'>
                <p><strong>Mã đơn hàng:</strong> <span style='color:#d97706;'>{order.OrderNumber}</span></p>
                <p><strong>Trạng thái:</strong> <span style='color:#d97706; font-weight: bold;'>Chờ thanh toán</span></p>
                <p><strong>Ngày tạo:</strong> {order.CreatedAt.ToLocalTime():dd/MM/yyyy HH:mm}</p>
            </div>");
            return sb.ToString() + BuildCommonOrderBodyHtml(order, formattedSubtotal, formattedShipping, formattedDiscount, formattedTotal, shipAddressStr);
        }

        public string BuildOrderPaymentSuccessHtml(Order order)
        {
            var sb = new StringBuilder();

            var formattedTotal = (order.TotalMinor ?? 0).ToString("N0") + " ₫";
            var formattedSubtotal = order.SubtotalMinor.ToString("N0") + " ₫";
            var formattedShipping = order.ShippingMinor.ToString("N0") + " ₫";
            var formattedDiscount = order.DiscountMinor > 0 ? "-" + order.DiscountMinor.ToString("N0") + " ₫" : "0 ₫";

            var shipAddressStr = order.ShipToAddress != null
                ? $"{order.ShipToAddress.RecipientName} ({order.ShipToAddress.Phone})<br/>{order.ShipToAddress.Line1}{(string.IsNullOrEmpty(order.ShipToAddress.Line2) ? "" : ", " + order.ShipToAddress.Line2)}, {order.ShipToAddress.City}"
                : "Địa chỉ đã cập nhật trên hệ thống";

            sb.Append($@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'/>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'/>
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f4f6f9; margin: 0; padding: 20px; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; background: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 15px rgba(0,0,0,0.08); }}
        .header {{ background: linear-gradient(135deg, #059669 0%, #10b981 100%); padding: 30px 20px; text-align: center; color: #ffffff; }}
        .header h1 {{ margin: 0; font-size: 24px; font-weight: 700; }}
        .header p {{ margin: 8px 0 0; opacity: 0.9; font-size: 14px; }}
        .content {{ padding: 25px 20px; }}
        .order-info {{ background-color: #ecfdf5; border-radius: 8px; padding: 15px; margin-bottom: 20px; border-left: 4px solid #10b981; }}
        .order-info p {{ margin: 4px 0; font-size: 14px; }}
        .table {{ width: 100%; border-collapse: collapse; margin-top: 15px; }}
        .table th {{ background-color: #f1f5f9; color: #475569; text-align: left; padding: 10px; font-size: 13px; text-transform: uppercase; letter-spacing: 0.5px; }}
        .table td {{ padding: 12px 10px; border-bottom: 1px solid #e2e8f0; font-size: 14px; }}
        .address-box {{ background: #fafafa; border: 1px solid #eee; border-radius: 8px; padding: 15px; margin-top: 20px; font-size: 14px; }}
        .footer {{ text-align: center; padding: 20px; background: #f8fafc; font-size: 12px; color: #94a3b8; border-top: 1px solid #e2e8f0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Thanh toán thành công! 🎉</h1>
            <p>Đơn hàng của bạn đã được xác nhận và đang được chuẩn bị giao</p>
        </div>
        <div class='content'>
            <div class='order-info'>
                <p><strong>Mã đơn hàng:</strong> <span style='color:#059669;'>{order.OrderNumber}</span></p>
                <p><strong>Trạng thái:</strong> <span style='color:#059669; font-weight: bold;'>Đã thanh toán (Qua VietQR SePay)</span></p>
                <p><strong>Thời gian thanh toán:</strong> {DateTime.Now:dd/MM/yyyy HH:mm}</p>
            </div>");
            return sb.ToString() + BuildCommonOrderBodyHtml(order, formattedSubtotal, formattedShipping, formattedDiscount, formattedTotal, shipAddressStr);
        }

        private string BuildCommonOrderBodyHtml(Order order, string formattedSubtotal, string formattedShipping, string formattedDiscount, string formattedTotal, string shipAddressStr)
        {
            var sb = new StringBuilder();
            sb.Append($@"
            <h3 style='font-size: 16px; margin-bottom: 10px; color: #1e293b;'>Chi tiết sản phẩm</h3>
            <table class='table'>
                <thead>
                    <tr>
                        <th>Sản phẩm</th>
                        <th style='text-align:center;'>SL</th>
                        <th style='text-align:right;'>Thành tiền</th>
                    </tr>
                </thead>
                <tbody>");

            foreach (var item in order.OrderItems)
            {
                var itemTotal = (item.LineTotalMinor ?? (item.UnitPriceMinor * item.Qty)).ToString("N0") + " ₫";
                sb.Append($@"
                    <tr>
                        <td>
                            <strong>{item.ProductName}</strong><br/>
                            <small style='color:#64748b;'>{item.SkuName}</small>
                        </td>
                        <td style='text-align:center;'>{item.Qty}</td>
                        <td style='text-align:right;'>{itemTotal}</td>
                    </tr>");
            }

            sb.Append($@"
                </tbody>
            </table>

            <div style='max-width: 250px; margin-left: auto; margin-top: 15px;'>
                <div style='display:flex; justify-between; margin-bottom: 4px; font-size: 14px;'>
                    <span style='color:#64748b;'>Tạm tính:</span>
                    <span style='margin-left:auto;'>{formattedSubtotal}</span>
                </div>
                <div style='display:flex; justify-between; margin-bottom: 4px; font-size: 14px;'>
                    <span style='color:#64748b;'>Phí vận chuyển:</span>
                    <span style='margin-left:auto;'>{formattedShipping}</span>
                </div>
                <div style='display:flex; justify-between; margin-bottom: 4px; font-size: 14px;'>
                    <span style='color:#64748b;'>Giảm giá:</span>
                    <span style='margin-left:auto; color:#ef4444;'>{formattedDiscount}</span>
                </div>
                <div style='display:flex; justify-between; margin-top: 10px; padding-top: 10px; border-top: 2px solid #e2e8f0; font-size: 16px; font-weight: 700; color: #059669;'>
                    <span>Tổng thanh toán:</span>
                    <span style='margin-left:auto;'>{formattedTotal}</span>
                </div>
            </div>

            <div class='address-box'>
                <h4 style='margin:0 0 8px 0; color:#334155;'>📍 Địa chỉ giao hàng</h4>
                <p style='margin:0; color:#475569; line-height: 1.5;'>{shipAddressStr}</p>
            </div>
        </div>
        <div class='footer'>
            <p>Nếu bạn có bất kỳ câu hỏi nào, vui lòng liên hệ với bộ phận CSKH của chúng tôi.</p>
            <p>© {DateTime.Now.Year} E-Commerce System. All rights reserved.</p>
        </div>
    </div>
</body>
</html>");

            return sb.ToString();
        }

        public string BuildOrderStatusUpdateHtml(Order order, string statusTitle, string statusDescription, string? note = null)
        {
            var sb = new StringBuilder();

            sb.Append($@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'/>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'/>
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f4f6f9; margin: 0; padding: 20px; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; background: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 15px rgba(0,0,0,0.08); }}
        .header {{ background: linear-gradient(135deg, #0284c7 0%, #2563eb 100%); padding: 25px 20px; text-align: center; color: #ffffff; }}
        .header h1 {{ margin: 0; font-size: 22px; font-weight: 700; }}
        .content {{ padding: 25px 20px; }}
        .status-card {{ background: #f0f9ff; border: 1px solid #bae6fd; border-radius: 8px; padding: 15px; margin-bottom: 20px; }}
        .status-title {{ font-size: 16px; font-weight: 700; color: #0369a1; margin-bottom: 5px; }}
        .status-desc {{ font-size: 14px; color: #334155; margin: 0; }}
        .footer {{ text-align: center; padding: 20px; background: #f8fafc; font-size: 12px; color: #94a3b8; border-top: 1px solid #e2e8f0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Cập nhật trạng thái đơn hàng</h1>
        </div>
        <div class='content'>
            <p>Xin chào,</p>
            <p>Đơn hàng <strong style='color:#2563eb;'>#{order.OrderNumber}</strong> của bạn vừa được cập nhật trạng thái mới:</p>
            
            <div class='status-card'>
                <div class='status-title'>📌 {statusTitle}</div>
                <div class='status-desc'>{statusDescription}</div>
                {(string.IsNullOrWhiteSpace(note) ? "" : $"<p style='margin-top:10px; font-size:13px; color:#64748b;'><strong>Ghi chú thêm:</strong> {note}</p>")}
            </div>

            <p style='font-size:14px; color:#64748b;'>Bạn có thể kiểm tra chi tiết đơn hàng bằng cách đăng nhập vào tài khoản trên website của chúng tôi.</p>
        </div>
        <div class='footer'>
            <p>© {DateTime.Now.Year} E-Commerce System. All rights reserved.</p>
        </div>
    </div>
</body>
</html>");

            return sb.ToString();
        }
    }
}
