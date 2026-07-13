using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.Options;
using SecureEduApi.Common.Exceptions;
using SecureEduApi.Domain.Entities;
using Microsoft.Extensions.Options;

namespace SecureEduApi.Infrastructure.Implementations;

/// <summary>
/// Resolves protected video sources after authorization. The encrypted source reference is
/// never returned to callers; only player-safe descriptor inputs are exposed.
/// </summary>
public sealed class VideoSourceResolver : IVideoSourceResolver
{
    private readonly IVideoSourceRepository _videoSources;
    private readonly VideoSourcesOptions _options;

    public VideoSourceResolver(IVideoSourceRepository videoSources, IOptions<VideoSourcesOptions> options)
    {
        _videoSources = videoSources;
        _options = options.Value;
    }

    public async Task<PlaybackDescriptorInput> ResolveAsync(Guid videoSourceId, CancellationToken cancellationToken = default)
    {
        var source = await _videoSources.GetByIdAsync(videoSourceId, cancellationToken);
        if (source is null || source.SourceStatus != Domain.Enums.SourceStatus.Active)
        {
            throw new DomainException("VIDEO_SOURCE_NOT_FOUND", "The video source is not available.");
        }

        return new PlaybackDescriptorInput(
            string.IsNullOrWhiteSpace(source.ContentType) ? _options.DefaultContentType : source.ContentType,
            _options.DefaultLicenseRequired,
            _options.DefaultDeliveryMode,
            _options.DefaultStreamPolicy);
    }
}
