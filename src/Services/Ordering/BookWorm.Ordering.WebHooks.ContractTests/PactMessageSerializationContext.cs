using System.Text.Json;
using System.Text.Json.Serialization;
using BookWorm.Contracts;

namespace BookWorm.Ordering.WebHooks.ContractTests;

[JsonSerializable(typeof(UserCheckedOutIntegrationEvent))]
[JsonSerializable(typeof(OrderStatusChangedToCancelIntegrationEvent))]
[JsonSerializable(typeof(OrderStatusChangedToCompleteIntegrationEvent))]
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
internal sealed partial class PactMessageSerializationContext : JsonSerializerContext;
