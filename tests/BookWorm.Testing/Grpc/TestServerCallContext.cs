using System.Net;
using BookWorm.Constants.Core;
using Grpc.Core;

namespace BookWorm.Testing.Grpc;

public sealed class TestServerCallContext(
    Metadata? requestHeaders = null,
    CancellationToken cancellationToken = default,
    DateTime? deadline = null,
    Metadata? responseTrailers = null,
    WriteOptions? writeOptions = null,
    AuthContext? authContext = null
) : ServerCallContext
{
    private readonly Dictionary<object, object> _userState = [];

    protected override string MethodCore => "test";

    protected override string HostCore => Network.Localhost;

    protected override string PeerCore => IPAddress.Loopback.ToString();

    protected override DateTime DeadlineCore { get; } = deadline ?? DateTime.UtcNow.AddMinutes(5);

    protected override Metadata RequestHeadersCore { get; } = requestHeaders ?? [];

    protected override CancellationToken CancellationTokenCore => cancellationToken;

    protected override Metadata ResponseTrailersCore { get; } = responseTrailers ?? [];

    protected override Status StatusCore { get; set; }

    protected override WriteOptions? WriteOptionsCore
    {
        get => writeOptions;
        set => _ = value;
    }

    protected override AuthContext AuthContextCore { get; } =
        authContext ?? new AuthContext("anonymous", []);

    protected override IDictionary<object, object> UserStateCore => _userState;

    public void SetUserState(object key, object value)
    {
        _userState[key] = value;
    }

    protected override ContextPropagationToken CreatePropagationTokenCore(
        ContextPropagationOptions? options
    )
    {
        throw new NotSupportedException(
            "Context propagation tokens are not supported in TestServerCallContext."
        );
    }

    protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders)
    {
        return Task.CompletedTask;
    }

    public static TestServerCallContext Create(
        Metadata? requestHeaders = null,
        CancellationToken ct = default
    )
    {
        return new(requestHeaders ?? [], ct);
    }
}
