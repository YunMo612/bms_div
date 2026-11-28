using System.IO.Compression;
using System.Xml.Linq;

namespace BmsDiv.Core;

internal static class DawProject
{
    public static ExportResult Write(Grouping grouping, string path)
    {
        var chart = grouping.Chart;
        var timeline = Timeline.Build(chart);
        var audio = AudioClips.Build(chart, timeline);
        var media = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var firstMeter = timeline.Meters[0];
        var structure = new XElement("Structure");
        var lanes = Seconds("Lanes");
        var arrangement = new XElement("Arrangement", lanes);
        var project = new XDocument(new XElement("Project", new XAttribute("version", "1.0"),
            new XElement("Application", new XAttribute("name", "BMS_div"), new XAttribute("version", "1.0")),
            new XElement("Transport",
                new XElement("Tempo", new XAttribute("id", "tempo"), new XAttribute("unit", "bpm"),
                    new XAttribute("value", timeline.Tempos[0].Bpm)),
                new XElement("TimeSignature", new XAttribute("id", "signature"), Signature(firstMeter))),
            structure, arrangement));

        if (timeline.Tempos.Count > 1)
            arrangement.Add(Seconds("TempoAutomation", new XAttribute("unit", "bpm"), Target("tempo"),
                timeline.Tempos.Select(point => new XElement("RealPoint", new XAttribute("time", point.Seconds),
                    new XAttribute("value", point.Bpm), new XAttribute("interpolation", "hold")))));
        if (timeline.Meters.Count > 1)
            arrangement.Add(Seconds("TimeSignatureAutomation", Target("signature"),
                timeline.Meters.Select(point => new XElement("TimeSignaturePoint", new XAttribute("time", point.Seconds), Signature(point)))));

        var number = 0;
        foreach (var (name, ids) in grouping.Groups)
        {
            var id = $"group_{++number}";
            var group = Track(id, name, "tracks", "submix", "master_channel");
            structure.Add(group);
            foreach (var soundId in ids)
                AddSound(group, chart.Keysounds[soundId], id);
        }

        foreach (var sound in grouping.Remaining)
            AddSound(structure, sound, "master");
        structure.Add(Track("master", "Master", "audio", "master", volume: timeline.MasterVolume / 300));

        var metadata = new XDocument(new XElement("MetaData", new XElement("Title", chart.Name)));
        AtomicFile.Write(path, stream =>
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
            using (var entry = archive.CreateEntry("project.xml").Open())
                project.Save(entry);
            using (var entry = archive.CreateEntry("metadata.xml").Open())
                metadata.Save(entry);
            foreach (var (file, entry) in media)
                archive.CreateEntryFromFile(file, entry, CompressionLevel.Optimal);
        });
        return new(path, Warnings: audio.Warnings);

        void AddSound(XElement parent, Keysound sound, string destination)
        {
            if (!audio.ById.TryGetValue(sound.Id, out var clips))
                return;
            if (!media.TryGetValue(sound.Path, out var entry))
            {
                entry = $"audio/{media.Count + 1:0000}{Path.GetExtension(sound.Path).ToLowerInvariant()}";
                media.Add(sound.Path, entry);
            }

            var id = $"sound_{destination}_{sound.Id}";
            parent.Add(Track(id, sound.Stem, "audio", "regular", destination + "_channel"));
            lanes.Add(Seconds("Lanes", new XAttribute("track", id), Seconds("Clips", clips.Select(clip =>
                new XElement("Clip", new XAttribute("name", sound.Name), new XAttribute("time", clip.Trigger.Seconds),
                    new XAttribute("duration", clip.Duration), new XAttribute("contentTimeUnit", "seconds"),
                    new XAttribute("playStart", 0),
                    Seconds("Audio", new XAttribute("duration", clip.Info.Duration),
                        new XAttribute("sampleRate", clip.Info.SampleRate), new XAttribute("channels", clip.Info.Channels),
                        new XElement("File", new XAttribute("path", entry))))))));
        }
    }

    private static XElement Seconds(string name, params object[] content) =>
        new(name, new XAttribute("timeUnit", "seconds"), content);

    private static XElement Target(string id) => new("Target", new XAttribute("parameter", id));

    private static XAttribute[] Signature(MeterPoint meter) =>
        [new("numerator", meter.Numerator), new("denominator", meter.Denominator)];

    private static XElement Track(string id, string name, string content, string role, string? destination = null, double volume = 1) =>
        new("Track", new XAttribute("id", id), new XAttribute("name", name), new XAttribute("contentType", content),
            new XAttribute("loaded", true),
            new XElement("Channel", new XAttribute("id", id + "_channel"), new XAttribute("audioChannels", 2),
                new XAttribute("role", role), destination is null ? null : new XAttribute("destination", destination),
                new XElement("Mute", new XAttribute("value", false)),
                new XElement("Pan", new XAttribute("unit", "normalized"), new XAttribute("min", 0),
                    new XAttribute("max", 1), new XAttribute("value", 0.5)),
                new XElement("Volume", new XAttribute("unit", "linear"), new XAttribute("min", 0),
                    new XAttribute("max", Math.Max(2, volume)), new XAttribute("value", volume))));
}
