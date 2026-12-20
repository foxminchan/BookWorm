using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace BookWorm.Chassis.AI.Search;

internal sealed class HybridSearch(
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    VectorStoreCollection<Guid, TextSnippet> collection
) : ISearch
{
    private static readonly ConditionalWeakTable<
        VectorStoreCollection<Guid, TextSnippet>,
        CollectionEnsureState
    > _collectionStates = [];

    public async Task<IReadOnlyList<TextSnippet>> SearchAsync(
        string text,
        ICollection<string> keywords,
        int maxResults = 20,
        CancellationToken cancellationToken = default
    )
    {
        await EnsureCollectionExistsOnceAsync(cancellationToken);

        var vectorCollection = (IKeywordHybridSearchable<TextSnippet>)collection;

        var vector = await embeddingGenerator.GenerateVectorAsync(
            text,
            cancellationToken: cancellationToken
        );

        var options = new HybridSearchOptions<TextSnippet>
        {
            VectorProperty = r => r.Vector,
            AdditionalProperty = r => r.Content,
        };

        var nearest = vectorCollection.HybridSearchAsync(
            vector,
            keywords,
            maxResults,
            options,
            cancellationToken
        );

        return await nearest.Select(result => result.Record).ToListAsync(cancellationToken);
    }

    private async ValueTask EnsureCollectionExistsOnceAsync(CancellationToken cancellationToken)
    {
        var state = _collectionStates.GetOrCreateValue(collection);

        if (Volatile.Read(ref state.Ensured))
        {
            return;
        }

        await state.Gate.WaitAsync(cancellationToken);

        try
        {
            if (Volatile.Read(ref state.Ensured))
            {
                return;
            }

            await collection.EnsureCollectionExistsAsync(cancellationToken);
            Volatile.Write(ref state.Ensured, true);
        }
        finally
        {
            state.Gate.Release();
        }
    }

    private sealed class CollectionEnsureState
    {
        public bool Ensured;
        public SemaphoreSlim Gate { get; } = new(1, 1);
    }
}
