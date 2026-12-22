using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MediaInfo;

namespace NzbDrone.Core.MediaFiles.AudioLanguage
{
    public interface IAudioTrackLayoutReader
    {
        /// <summary>Per-track layout from the ffprobe JSON MediaInfo already holds. Empty when unavailable.</summary>
        List<AudioTrackInfo> Read(MediaInfoModel mediaInfo);
    }

    public class FfprobeAudioTrackLayoutReader : IAudioTrackLayoutReader
    {
        private readonly Logger _logger;

        public FfprobeAudioTrackLayoutReader(Logger logger)
        {
            _logger = logger;
        }

        public List<AudioTrackInfo> Read(MediaInfoModel mediaInfo)
        {
            if (mediaInfo?.RawStreamData.IsNullOrWhiteSpace() ?? true)
            {
                return new List<AudioTrackInfo>();
            }

            try
            {
                // krzw: parsed directly; the ffprobe library upstream moved to (Radarr 7) has no public
                // "analysis from stored JSON" entry point
                using var document = JsonDocument.Parse(mediaInfo.RawStreamData);

                if (!document.RootElement.TryGetProperty("streams", out var streams) || streams.ValueKind != JsonValueKind.Array)
                {
                    return new List<AudioTrackInfo>();
                }

                return streams.EnumerateArray()
                    .Where(s => GetString(s, "codec_type") == "audio")
                    .Select((s, position) => new { Stream = s, Index = s.TryGetProperty("index", out var i) && i.TryGetInt32(out var parsed) ? parsed : position })
                    .OrderBy(s => s.Index)
                    .Select((s, audioIndex) => new AudioTrackInfo
                    {
                        StreamIndex = audioIndex,
                        Codec = GetString(s.Stream, "codec_name"),
                        Channels = s.Stream.TryGetProperty("channels", out var c) && c.TryGetInt32(out var channels) ? channels : 0,
                        Language = GetTag(s.Stream, "language"),
                        Title = GetTag(s.Stream, "title") ?? GetTag(s.Stream, "TITLE")
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read the audio track layout from media info");
                return new List<AudioTrackInfo>();
            }
        }

        private static string GetString(JsonElement element, string name)
        {
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }

        private static string GetTag(JsonElement stream, string name)
        {
            if (!stream.TryGetProperty("tags", out var tags))
            {
                return null;
            }

            var value = GetString(tags, name);

            return value.IsNotNullOrWhiteSpace() ? value : null;
        }
    }
}
