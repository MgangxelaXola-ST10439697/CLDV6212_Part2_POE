using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace ABCRetailers.Functions.Functions
{
    public class QueueProcessorFunctions
    {
        [Function("OrderNotifications_Processor")]
        public void OrderNotificationsProcessor(
            [QueueTrigger("%QUEUE_ORDER_NOTIFICATIONS%", Connection = "STORAGE_CONNECTION")] string message,
            FunctionContext context)
        {
            var logger = context.GetLogger("OrderNotifications_Processor");
            logger.LogInformation($"Order notification message received: {message}");
        }

        [Function("StockUpdates_Processor")]
        public void StockUpdatesProcessor(
            [QueueTrigger("%QUEUE_STOCK_UPDATES%", Connection = "STORAGE_CONNECTION")] string message,
            FunctionContext context)
        {
            var logger = context.GetLogger("StockUpdates_Processor");
            logger.LogInformation($"Stock update message received: {message}");
        }
    }
}