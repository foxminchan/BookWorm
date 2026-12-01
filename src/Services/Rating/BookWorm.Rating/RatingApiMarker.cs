using Vogen;

[assembly: VogenDefaults(
    openApiSchemaCustomizations: OpenApiSchemaCustomizations.GenerateOpenApiMappingExtensionMethod
)]

namespace BookWorm.Rating;

[OpenApiMarker<FeedbackId>]
[OpenApiMarker<BookId>]
[EfCoreConverter<FeedbackId>]
[EfCoreConverter<BookId>]
[EfCoreConverter<UserId>]
public sealed partial class RatingApiMarker;
