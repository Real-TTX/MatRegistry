using System.Globalization;
using MatRegistry.Data;
using MatRegistry.Services;
using MatRegistry.Services.Registry;

namespace MatRegistry.Tests;

/// <summary>What the pages make of the raw values: how long ago, durations, shares, short names, and the layers of an image with the steps that made them.</summary>
public sealed class PresentationTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 6, 10, 9, 0, 0, DateTimeKind.Utc); // 11:00 in Berlin
    private readonly CultureInfo _culture = CultureInfo.CurrentUICulture;

    public PresentationTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-GB");

    public void Dispose() => CultureInfo.CurrentUICulture = _culture;

    [Theory]
    [InlineData("2026-06-10T08:59:30", "just now")]
    [InlineData("2026-06-10T08:48:00", "12 min ago")]
    [InlineData("2026-06-10T04:00:00", "5 h ago")]
    [InlineData("2026-06-09T20:00:00", "yesterday")]
    [InlineData("2026-06-09T22:30:00", "10 h ago")] // 00:30 of the same day in Berlin
    [InlineData("2026-06-06T09:00:00", "4 days ago")]
    [InlineData("2026-05-20T09:00:00", "20 May")]
    [InlineData("2025-12-24T09:00:00", "24 Dec 2025")]
    public void A_moment_says_how_long_ago_it_was(string utc, string expected)
        => Assert.Equal(expected, Dates.Ago(DateTime.Parse(utc, CultureInfo.InvariantCulture), "Europe/Berlin", Now));

    [Fact]
    public void Half_past_eleven_yesterday_is_minutes_ago_just_after_midnight()
        => Assert.Equal("45 min ago", Dates.Ago(new DateTime(2026, 6, 9, 21, 30, 0), "Europe/Berlin", new DateTime(2026, 6, 9, 22, 15, 0)));

    [Fact]
    public void No_moment_is_no_text() => Assert.Equal(string.Empty, Dates.Ago(null, "Europe/Berlin", Now));

    [Theory]
    [InlineData(0, "1 s")]
    [InlineData(42, "42 s")]
    [InlineData(125, "2 min 5 s")]
    [InlineData(3780, "1 h 3 min")]
    public void A_duration_is_short(int seconds, string expected) => Assert.Equal(expected, Dates.Span(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData(0, 100, 0)]
    [InlineData(1, 100000, 1)]
    [InlineData(50, 200, 25)]
    [InlineData(300, 200, 100)]
    [InlineData(5, 0, 0)]
    public void A_share_is_between_0_and_100_and_something_is_never_nothing(long part, long whole, int expected) => Assert.Equal(expected, Ui.Percent(part, whole));

    [Theory]
    [InlineData("https://registry-1.docker.io", "docker.io")]
    [InlineData("https://ghcr.io", "ghcr.io")]
    [InlineData("http://localhost:5000/", "localhost:5000")]
    [InlineData("", "")]
    public void An_address_is_shown_as_its_host(string url, string expected) => Assert.Equal(expected, Ui.HostOf(url));

    [Theory]
    [InlineData("application/vnd.oci.image.layer.v1.tar+gzip", "tar+gzip")]
    [InlineData("application/vnd.oci.image.config.v1+json", "json")]
    [InlineData("application/vnd.docker.image.rootfs.diff.tar.gzip", "gzip")]
    [InlineData("application/spdx+json", "spdx+json")]
    public void A_media_type_is_shown_by_its_end(string mediaType, string expected) => Assert.Equal(expected, Ui.MediaKind(mediaType));

    [Theory]
    [InlineData("/bin/sh -c #(nop)  CMD [\"nginx\"]", "CMD [\"nginx\"]")]
    [InlineData("/bin/sh -c apk add   curl", "RUN apk add curl")]
    [InlineData("RUN /bin/sh -c apk add curl # buildkit", "RUN apk add curl")]
    [InlineData("COPY /out . # buildkit", "COPY /out .")]
    public void A_step_loses_the_noise_of_the_builder(string step, string expected) => Assert.Equal(expected, ImageLayers.Command(step));

    [Fact]
    public void Every_layer_gets_the_step_that_made_it()
    {
        var list = ImageLayers.Of([Blob(ReferenceKind.Config, "c", 10), Blob(ReferenceKind.Layer, "a", 400), Blob(ReferenceKind.Layer, "b", 100)],
            Config(("ADD rootfs /", false), ("ENV A=1", true), ("COPY . .", false)));
        Assert.Equal([(1, "ADD rootfs /"), (2, "COPY . ."), (0, null)], list.Rows.Select(r => (r.Number, r.Step)));
        Assert.True(list.Rows[^1].IsConfig);
        Assert.Equal((400L, 510L), (list.Largest, list.Total));
    }

    [Fact]
    public void Steps_that_do_not_fit_the_layers_are_left_out()
        => Assert.All(ImageLayers.Of([Blob(ReferenceKind.Layer, "a", 400)], Config(("ADD rootfs /", false), ("COPY . .", false))).Rows, r => Assert.Null(r.Step));

    [Fact]
    public void An_image_without_layers_or_config_is_empty() => Assert.Equal((0, 0L, 0L), (ImageLayers.Of([], null).Rows.Count, ImageLayers.Of([], null).Largest, ImageLayers.Of([], null).Total));

    private static ReferenceRow Blob(ReferenceKind kind, string digest, long size) => new(kind, 0, digest, "application/octet-stream", size, null, true, 0);

    private static ImageConfig Config(params (string Step, bool Empty)[] steps)
        => ImageConfig.Parse(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { history = steps.Select(s => new { created_by = s.Step, empty_layer = s.Empty }) }))!;
}
