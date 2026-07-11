//Apache2, 2017-present, WinterDev
//Apache2, 2014-2016, Samuel Carlsson, WinterDev

using System;
using System.IO;

using Typography.OpenFont.Tables;

namespace Typography.OpenFont
{
    [Flags]
    public enum ReadFlags
    {
        Full = 0,
        Name = 1,
        Metrics = 1 << 2
    }

    public class OpenFontException : Exception
    {
        public OpenFontException() { }
        public OpenFontException(string msg) : base(msg) { }
    }

    public class OpenFontNotSupportedException : Exception
    {
        public OpenFontNotSupportedException() { }
        public OpenFontNotSupportedException(string msg) : base(msg) { }
    }

    public class OpenFontReader
    {
        /// <summary>
        /// read a typeface from stream (.ttf / .otf)
        /// </summary>
        public Typeface Read(Stream stream, int streamStartOffset = 0, ReadFlags readFlags = ReadFlags.Full)
        {
            Typeface typeface = new Typeface();
            if (Read(typeface, stream, streamStartOffset, readFlags))
            {
                return typeface;
            }
            return null;
        }

        internal bool Read(Typeface typeface, Stream stream, int streamStartOffset = 0, ReadFlags readFlags = ReadFlags.Full)
        {
            if (streamStartOffset > 0)
            {
                stream.Seek(streamStartOffset, SeekOrigin.Begin);
            }
            using (var input = new ByteOrderSwappingBinaryReader(stream))
            {
                ushort majorVersion = input.ReadUInt16();
                ushort minorVersion = input.ReadUInt16();

                // Only support direct .ttf / .otf (no TTC, WOFF, WOFF2)

                ushort tableCount = input.ReadUInt16();
                ushort searchRange = input.ReadUInt16();
                ushort entrySelector = input.ReadUInt16();
                ushort rangeShift = input.ReadUInt16();

                var tables = new TableEntryCollection();
                for (int i = 0; i < tableCount; i++)
                {
                    tables.AddEntry(new UnreadTableEntry(ReadTableHeader(input)));
                }

                return ReadTableEntryCollection(typeface, tables, input);
            }
        }

        readonly struct EntriesReaderHelper
        {
            readonly TableEntryCollection _tables;
            readonly BinaryReader _input;

            public EntriesReaderHelper(TableEntryCollection tables, BinaryReader input)
            {
                _tables = tables;
                _input = input;
            }

            public T Read<T>(T resultTable) where T : TableEntry
            {
                if (_tables.TryGetTable(resultTable.Name, out TableEntry found))
                {
                    if (found is UnreadTableEntry unreadTableEntry)
                    {
                        resultTable.Header = found.Header;
                        if (unreadTableEntry.HasCustomContentReader)
                        {
                            resultTable = unreadTableEntry.CreateTableEntry(_input, resultTable);
                        }
                        else
                        {
                            resultTable.LoadDataFrom(_input);
                        }
                        _tables.ReplaceTable(resultTable);
                        return resultTable;
                    }
                    else
                    {
#if DEBUG
                        System.Diagnostics.Debug.WriteLine("this table is already loaded");
                        if (!(found is T))
                        {
                            throw new OpenFontNotSupportedException();
                        }
#endif
                        return found as T;
                    }
                }
                return null;
            }
        }

        internal bool ReadTableEntryCollection(Typeface typeface, TableEntryCollection tables, BinaryReader input)
        {
            typeface.SetTableEntryCollection(tables.CloneTableHeaders());

            var rd = new EntriesReaderHelper(tables, input);

            //PART 1: basic information
            OS2Table os2Table = rd.Read(new OS2Table());
            NameEntry nameEntry = rd.Read(new NameEntry());
            Head head = rd.Read(new Head());
            MaxProfile maxProfile = rd.Read(new MaxProfile());
            HorizontalHeader horizontalHeader = rd.Read(new HorizontalHeader());
            HorizontalMetrics horizontalMetrics = rd.Read(new HorizontalMetrics(horizontalHeader.NumberOfHMetrics, maxProfile.GlyphCount));

            // USE_TYPO_METRICS check (bit 7 of fsSelection)
            typeface._useTypographicMertic = os2Table != null && ((os2Table.fsSelection >> 7) & 0x1) != 0;

            Cmap cmaps = rd.Read(new Cmap());
            HorizontalDeviceMetrics hdmx = rd.Read(new HorizontalDeviceMetrics());
            Kern kern = rd.Read(new Kern());

            //PART 2: glyphs detail
            //2.1 TrueType font
            GlyphLocations glyphLocations = rd.Read(new GlyphLocations(maxProfile.GlyphCount, head.WideGlyphLocations));
            Glyf glyf = rd.Read(new Glyf(glyphLocations));

            //2.2 CFF font
            PostTable postTable = rd.Read(new PostTable());
            CFFTable cff = rd.Read(new CFFTable());

            bool isPostScriptOutline = false;

            typeface.SetBasicTypefaceTables(os2Table, nameEntry, head, horizontalMetrics);

            if (glyf == null)
            {
                if (cff == null)
                {
                    throw new OpenFontNotSupportedException();
                }
                else
                {
                    isPostScriptOutline = true;
                    typeface.SetCffFontSet(cff.Cff1FontSet);
                }
            }
            else
            {
                typeface.SetTtfGlyphs(glyf.Glyphs);
            }

            typeface.CmapTable = cmaps;
            typeface.KernTable = kern;
            typeface.MaxProfile = maxProfile;
            typeface.HheaTable = horizontalHeader;

            typeface.PostTable = postTable;

#if DEBUG
            if (typeface.IsCffFont)
            {
                typeface.UpdateAllCffGlyphBounds();
            }
#endif
            typeface.UpdateFrequentlyUsedValues();
            return true;
        }

        static TableHeader ReadTableHeader(BinaryReader input)
        {
            return new TableHeader(
                input.ReadUInt32(),
                input.ReadUInt32(),
                input.ReadUInt32(),
                input.ReadUInt32());
        }
    }
}
