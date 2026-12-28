namespace MoreTerra.Tests;

// A sectioned PC world, independent of MoreTerra's reader, writer and tile definitions.
internal static class WorldFixture
{
    public static void Write(string path, int version = 318, int firstStyle = 0, int secondStyle = 0,
        (int X, int Tile, int FrameX, int FrameY)[]? samples = null, string worldName = "Fixture World", Guid guid = default,
        int secondItem = 13, bool dressers = false)
    {
        using var file = File.Create(path);
        using var w = new BinaryWriter(file);
        w.Write(version);
        w.Write("relogic\x02"u8);
        w.Write(1);
        w.Write(0L);
        w.Write((short)6);
        long table = file.Position;
        w.Write(new byte[6 * sizeof(int)]);
        w.Write((short)512);
        var frames = new byte[64];
        foreach (int id in new[] { 12, 21, 88, 178, 185, 186, 187, 467 })
            frames[id / 8] |= (byte)(1 << (id % 8));
        w.Write(frames);

        void Section(int index)
        {
            w.Write(0x12345678); // Sections need not be contiguous.
            int offset = (int)file.Position;
            file.Position = table + index * sizeof(int);
            w.Write(offset);
            file.Position = offset;
        }

        Section(0);
        w.Write(worldName);
        if (version == 179) w.Write(123);
        if (version > 179) w.Write("12345");
        if (version >= 179) w.Write(1234L);
        if (version >= 181) w.Write(guid.ToByteArray());
        w.Write(42);
        w.Write(0); w.Write(7680); w.Write(0); w.Write(6720);
        w.Write(420); w.Write(480);
        // Mode, seed flags and timestamps for the layouts exercised below.
        int modeBytes = version switch
        {
            < 209 => 1, 230 => 6, 268 or 269 or 293 or 294 => 12, >= 302 => 13,
            _ => throw new ArgumentOutOfRangeException(nameof(version))
        };
        w.Write(new byte[modeBytes + (version >= 284 ? 16 : 8)]);
        w.Write(new byte[1 + 17 * sizeof(int)]); // Moon, tree and background styles
        w.Write(140); w.Write(60);
        w.Write(90.0); w.Write(130.0);
        w.Write(new byte[160]); // Remaining events and weather fields

        Section(1);
        for (int x = 0; x < 480; x++)
        {
            int next = 0;
            void AirUntil(int y)
            {
                int repeat = y - next - 1;
                if (repeat < 0) return;
                if (repeat <= 255)
                {
                    w.Write((byte)0x40);
                    w.Write((byte)repeat);
                }
                else
                {
                    w.Write((byte)0x80);
                    w.Write((short)repeat);
                }
                next = y;
            }

            void Frame(int id, int frameX, int frameY, bool water = false)
            {
                w.Write((byte)(2 | (id > 255 ? 32 : 0) | (water ? 8 : 0)));
                if (id > 255) w.Write((ushort)id);
                else w.Write((byte)id);
                w.Write((short)frameX);
                w.Write((short)frameY);
                if (water) w.Write((byte)255);
                next++;
            }

            void Object(int left, int top, int id, bool water = false, int style = 0)
            {
                int width = id == 88 ? 3 : 2;
                if (x < left || x >= left + width) return;
                AirUntil(top);
                for (int dy = 0; dy < 2; dy++)
                    Frame(id, (style * width + x - left) * 18, dy * 18, water);
            }

            Object(60, 120, 12, water: true);
            Object(100, 120, 12);
            Object(60, 180, dressers ? 88 : version >= 225 ? 467 : 21, style: firstStyle);
            Object(100, 180, dressers ? 88 : 21, style: secondStyle);
            if (x is >= 139 and <= 141)
            {
                AirUntil(120);
                w.Write(new byte[] { 0x42, 8, 2 }); // Three gold tiles
                next += 3;
            }
            if (x == 24)
            {
                AirUntil(24);
                w.Write(new byte[] { 2, 0 }); // First pixel after old-lighting crop
                next++;
            }
            if (x == 70 && version >= 269)
            {
                AirUntil(250);
                w.Write(new byte[] { 0x23, 1, 9, 2, 244, 1, 7 }); // Coated, painted tile 500
                w.Write(new byte[] { 5, 1, 0x50, 0, 3, 1 }); // Painted wall 256
                w.Write(new byte[] { 9, 1, 0x80, 255 }); // Shimmer
                w.Write(new byte[] { 2, 1 }); // Stone after variable-length fields
                next += 4;
            }
            if (samples != null)
            {
                foreach (var sample in samples)
                {
                    if (sample.X != x) continue;
                    AirUntil(320);
                    Frame(sample.Tile, sample.FrameX, sample.FrameY);
                }
            }
            AirUntil(420);
        }

        Section(2);
        w.Write((short)2);
        if (version < 294) w.Write((short)40);
        foreach (int x in new[] { 60, 100 })
        {
            w.Write(x); w.Write(180);
            w.Write(dressers ? x == 60 ? "Wardrobe" : "" : $"Chest {x}");
            int slots = version >= 294 && x == 100 && !dressers ? 3 : 40;
            if (version >= 294) w.Write(slots);
            if (dressers && x == 100)
            {
                w.Write(new byte[2 * slots]);
                continue;
            }
            w.Write((short)5); w.Write(2); w.Write((byte)0);
            w.Write((short)2); w.Write(1); w.Write((byte)0);
            w.Write(new byte[2 * (slots - 3)]);
            w.Write((short)1); w.Write(x == 60 ? 29 : secondItem); w.Write((byte)7);
        }

        Section(3);
        w.Write((short)1);
        w.Write("Readable sign"); w.Write(80); w.Write(300);
        Section(4);
        if (version >= 268) { w.Write(1); w.Write(22); }
        foreach (bool guide in new[] { false, true })
        {
            w.Write(true);
            if (version >= 190) w.Write(guide ? 22 : 9999);
            else w.Write(guide ? "Guide" : "Unknown visitor");
            w.Write(guide ? "Brian" : "Visitor");
            w.Write(guide ? 969f : 600f); w.Write(969f);
            w.Write(false); w.Write(30); w.Write(40);
            if (version >= 213) { w.Write((byte)1); w.Write(2); }
            if (version >= 315) w.Write(true);
        }
        w.Write(false);
        Section(5);
        w.Write(true); w.Write(worldName); w.Write(42);
    }
}
