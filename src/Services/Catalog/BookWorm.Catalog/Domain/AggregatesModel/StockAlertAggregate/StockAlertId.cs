using Vogen;

namespace BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate;

[ValueObject<Guid>(Conversions.SystemTextJson)]
public readonly partial struct StockAlertId;
