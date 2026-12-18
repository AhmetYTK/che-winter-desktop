using System;
using System.Collections.Generic;
using System.Windows;

namespace WinterOverlay
{
    // The pile keeps its own layout so resting gifts need no animation timer.
    internal sealed class GiftPile
    {
        internal const double Size = 16;
        const double Pitch = 20;
        const int MaxRows = 4;
        const int MaxGifts = 320;

        internal sealed class Parcel
        {
            internal double Fraction;
            internal int Palette;
            internal Point Center;
        }

        readonly List<Parcel> parcels = new List<Parcel>();
        int[] heights = new int[0];
        int[] limits = new int[0];
        double width;
        double height;
        Rect composer = Rect.Empty;

        internal IEnumerable<Parcel> Parcels
        {
            get { return parcels; }
        }
        internal int Count
        {
            get { return parcels.Count; }
        }

        internal bool Layout(double w, double h, Rect field)
        {
            if (w == width && h == height && field == composer)
                return false;
            width = w;
            height = h;
            composer = field;
            int columns = Math.Max(1, (int)(w / Pitch));
            heights = new int[columns];
            limits = new int[columns];
            int rows = Math.Min(MaxRows, Math.Max(1, (int)(h * 0.14 / Pitch)));
            for (int i = 0; i < columns; i++)
            {
                double x = CenterX(i);
                limits[i] = rows;
                if (!field.IsEmpty && x + Pitch / 2 >= field.Left && x - Pitch / 2 <= field.Right)
                    limits[i] = Math.Min(rows, Math.Max(0, (int)((h - field.Bottom - 4) / Pitch)));
            }
            Rebuild();
            return true;
        }

        int Column(double x)
        {
            return Math.Max(0, Math.Min(heights.Length - 1, (int)(x / width * heights.Length)));
        }

        double CenterX(int column)
        {
            return (column + 0.5) * width / heights.Length;
        }

        double Floor(int row)
        {
            return height - Size / 2 - 2 - row * Pitch;
        }

        internal double LandingY(double x)
        {
            int column = Column(x);
            int row = Math.Min(heights[column], limits[column] - 1);
            return row < 0 ? height + Pitch : Floor(row);
        }

        // Keep the original horizontal position when a window shrinks and grows again.
        void Rebuild()
        {
            Array.Clear(heights, 0, heights.Length);
            foreach (Parcel parcel in parcels)
            {
                int column = Column(parcel.Fraction * width);
                if (heights[column] >= limits[column])
                {
                    parcel.Center = new Point(-Pitch, -Pitch);
                    continue;
                }
                parcel.Center = new Point(CenterX(column), Floor(heights[column]++));
            }
        }

        internal bool Land(double x, int palette)
        {
            int column = Column(x);
            if (limits[column] == 0)
                return false;
            if (heights[column] >= limits[column])
            {
                // A full stack accepts a fresh top parcel without growing into the conversation.
                Point top = new Point(CenterX(column), LandingY(x));
                foreach (Parcel parcel in parcels)
                    if (parcel.Center == top)
                    {
                        parcel.Palette = palette;
                        return true;
                    }
                return false;
            }
            if (parcels.Count == MaxGifts)
            {
                parcels.RemoveAt(0);
                Rebuild();
            }
            parcels.Add(
                new Parcel
                {
                    Fraction = CenterX(column) / width,
                    Center = new Point(CenterX(column), Floor(heights[column]++)),
                    Palette = palette,
                }
            );
            return true;
        }

        internal void Clear()
        {
            parcels.Clear();
            Array.Clear(heights, 0, heights.Length);
        }
    }
}
