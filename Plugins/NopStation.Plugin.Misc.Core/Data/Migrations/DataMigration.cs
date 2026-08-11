using FluentMigrator;
using Nop.Data;
using Nop.Data.Migrations;
using NopStation.Plugin.Misc.Core.Domains.SMS;

namespace NopStation.Plugin.Misc.Core.Data.Migrations;

[NopMigration("2026-02-09 00:00:00", "NopStation.Core SMS template create", MigrationProcessType.NoMatter)]
public class DataMigration : ForwardOnlyMigration
{
    private readonly INopDataProvider _dataProvider;

    public DataMigration(INopDataProvider dataProvider)
    {
        _dataProvider = dataProvider;
    }

    public override void Up()
    {
        var messageTemplates = new List<SmsTemplate>
        {
            new() {
                Name = SmsTemplateSystemNames.CUSTOMER_EMAIL_VALIDATION_MESSAGE,
                Body = $"%Store.Name%, {Environment.NewLine}Check your email to activate your account. {Environment.NewLine}%Store.Name%",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.PRIVATE_MESSAGE_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}You have received a new private message.",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.CUSTOMER_WELCOME_MESSAGE,
                Body = $"We welcome you to %Store.Name%.{Environment.NewLine}You can now take part in the various services we have to offer you. Some of these services include:{Environment.NewLine}Permanent Cart - Any products added to your online cart remain there until you remove them, or check them out.{Environment.NewLine}Address Book - We can now deliver your products to another address other than yours! This is perfect to send birthday gifts direct to the birthday-person themselves.{Environment.NewLine}Order History - View your history of purchases that you have made with us.{Environment.NewLine}Products Reviews - Share your opinions on products with our other customers.",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.NEW_FORUM_POST_MESSAGE,
                Body = $"%Store.Name%, {Environment.NewLine}A new post has been created in the topic %Forums.TopicName% at %Forums.ForumName% forum.{Environment.NewLine}Click here for more info.{Environment.NewLine}Post author: %Forums.PostAuthor%{Environment.NewLine}Post body: %Forums.PostBody%",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.NEW_FORUM_TOPIC_MESSAGE,
                Body = $"%Store.Name%, {Environment.NewLine}A new topic %Forums.TopicName% has been created at %Forums.ForumName% forum.{Environment.NewLine}Click here for more info.",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.CUSTOMER_REGISTERED_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}A new customer registered with your store. Below are the customer's details:{Environment.NewLine}Full name: %Customer.FullName%{Environment.NewLine}Email: %Customer.Email%.",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_CANCELLED_CUSTOMER_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}Your order has been cancelled. Below is the summary of the order.{Environment.NewLine}Order Number: %Order.OrderNumber%.",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_COMPLETED_CUSTOMER_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}Your order has been completed. Below is the summary of the order.{Environment.NewLine}Order Number: %Order.OrderNumber%.",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.SHIPMENT_DELIVERED_CUSTOMER_NOTIFICATION,
                Body = $" %Store.Name%, {Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}Good news! You order has been delivered.{Environment.NewLine}Order Number: %Order.OrderNumber%.",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.SHIPMENT_DELIVERED_CUSTOMER_OTP_NOTIFICATION,
                Body = $" %Store.Name%, {Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}Here is your OTP code: %Shipment.OTP%",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_PLACED_CUSTOMER_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}Thanks for buying from %Store.Name%. Order Number: %Order.OrderNumber%.",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_PLACED_ADMIN_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}%Order.CustomerFullName% (%Order.CustomerEmail%) has just placed an order from your store.",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.SHIPMENT_SENT_CUSTOMER_NOTIFICATION,
                Body = $" %Store.Name%, {Environment.NewLine}Hello %Order.CustomerFullName%!,{Environment.NewLine}Good news! You order has been shipped.{Environment.NewLine}Order Number: %Order.OrderNumber%",
                Active = true,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_PLACED_VENDOR_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}%Customer.FullName% (%Customer.Email%) has just placed an order.{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}.",
                Active = false,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_REFUNDED_CUSTOMER_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}Thanks for buying from %Store.Name%. Order #%Order.OrderNumber% has been has been refunded. Please allow 7-14 days for the refund to be reflected in your account.",
                //this template is disabled by default
                Active = false,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_REFUNDED_ADMIN_NOTIFICATION,
                Body = $"%Store.Name%. Order #%Order.OrderNumber% refunded', %Store.Name%, {Environment.NewLine}Order #%Order.OrderNumber% has been just refunded{Environment.NewLine}Amount refunded: %Order.AmountRefunded%{Environment.NewLine}Date Ordered: %Order.CreatedOn%.",
                //this template is disabled by default
                Active = false,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_PAID_ADMIN_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}Order #%Order.OrderNumber% has been just paid{Environment.NewLine}Date Ordered: %Order.CreatedOn%.",
                //this template is disabled by default
                Active = false,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_PAID_CUSTOMER_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}Thanks for buying from %Store.Name%. Order #%Order.OrderNumber% has been just paid. Order Number: %Order.OrderNumber%.",
                //this template is disabled by default
                Active = false,
            },
            new() {
                Name = SmsTemplateSystemNames.ORDER_PAID_VENDOR_NOTIFICATION,
                Body = $"%Store.Name%, {Environment.NewLine}Order #%Order.OrderNumber% has been just paid.{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}.",
                //this template is disabled by default
                Active = false,
            }
        };

        _dataProvider.BulkInsertEntities(messageTemplates);
    }
}
