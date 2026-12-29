using BookWorm.Basket;
using BookWorm.Catalog;
using BookWorm.Chassis;
using BookWorm.Chassis.AI.Agents;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Endpoints;
using BookWorm.Chassis.EventBus.Dispatcher;
using BookWorm.Chassis.Http;
using BookWorm.Chassis.Security.TokenExchange;
using BookWorm.Chat;
using BookWorm.Constants;
using BookWorm.Contracts;
using BookWorm.Finance;
using BookWorm.McpTools;
using BookWorm.Notification;
using BookWorm.Ordering;
using BookWorm.Ordering.WebHooks;
using BookWorm.Rating;
using BookWorm.Scheduler;
using BookWorm.SharedKernel;
using Assembly = System.Reflection.Assembly;

namespace BookWorm.ArchTests.Abstractions;

public closed class BaseTest
{
    protected static readonly Assembly BasketAssembly = typeof(BasketApiMarker).Assembly;
    protected static readonly Assembly CatalogAssembly = typeof(CatalogApiMarker).Assembly;
    protected static readonly Assembly ChatAssembly = typeof(IChatApiMarker).Assembly;
    protected static readonly Assembly FinanceAssembly = typeof(IFinanceApiMarker).Assembly;

    protected static readonly Assembly NotificationAssembly =
        typeof(INotificationApiMarker).Assembly;

    protected static readonly Assembly OrderingAssembly = typeof(OrderingApiMarker).Assembly;

    protected static readonly Assembly OrderingWebHooksAssembly =
        typeof(WebHooksApiMarker).Assembly;

    protected static readonly Assembly RatingAssembly = typeof(RatingApiMarker).Assembly;
    protected static readonly Assembly SchedulerAssembly = typeof(ISchedulerApiMarker).Assembly;
    protected static readonly Assembly McpToolsAssembly = typeof(IMcpToolsApiMarker).Assembly;
    protected static readonly Assembly ChassisAssembly = typeof(IChassisMarker).Assembly;
    protected static readonly Assembly ChassisAIAssembly = typeof(A2AClientFactory).Assembly;
    protected static readonly Assembly ChassisDataAssembly = typeof(IUnitOfWork).Assembly;

    protected static readonly Assembly ChassisEndpointsAssembly = typeof(IEndpoint).Assembly;

    protected static readonly Assembly ChassisEventBusAssembly = typeof(IEventDispatcher).Assembly;

    protected static readonly Assembly ChassisHttpAssembly =
        typeof(ServiceReferenceExtensions).Assembly;

    protected static readonly Assembly ChassisSecurityAssembly =
        typeof(AgentIdentityOptions).Assembly;

    protected static readonly Assembly ConstantsAssembly = typeof(IConstantsMarker).Assembly;
    protected static readonly Assembly ContractsAssembly = typeof(IContractsMarker).Assembly;
    protected static readonly Assembly SharedKernelAssembly = typeof(ISharedKernelMarker).Assembly;
}
