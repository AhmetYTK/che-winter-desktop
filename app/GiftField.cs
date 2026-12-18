using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace WinterOverlay
{
    public static partial class Program
    {
        // Each column retains its drawing until a parcel lands or loses support.
        sealed class GiftField : FrameworkElement
        {
            internal const double Size = 30;
            const double Pitch = 36;
            internal const double Radius = 90;
            const double Gravity = 1250;

            sealed class Cell
            {
                public int Palette;
                public double Y,
                    Speed;
            }

            sealed class Column
            {
                public readonly List<Cell> Cells = new List<Cell>();
                public readonly DrawingVisual Art = new DrawingVisual();
                public double X;
                public bool Moving,
                    Dirty;
            }

            readonly VisualCollection visuals;
            Column[] columns = new Column[0];
            int rows;
            double width,
                height,
                spacing;
            internal int Count { get; private set; }
            internal bool Full
            {
                get { return Count > 0 && Count == rows * columns.Length; }
            }
            internal bool Moving { get; private set; }

            internal GiftField()
            {
                visuals = new VisualCollection(this);
                IsHitTestVisible = false;
            }

            protected override int VisualChildrenCount
            {
                get { return visuals.Count; }
            }

            protected override Visual GetVisualChild(int index)
            {
                return visuals[index];
            }

            internal void Clear()
            {
                visuals.Clear();
                columns = new Column[0];
                width = height = 0;
                Count = 0;
                Moving = false;
            }

            internal void Layout(double w, double h)
            {
                if (w == width && h == height)
                    return;

                var previous = columns;
                double oldWidth = width;
                Clear();
                Width = width = w;
                Height = height = h;
                // Scale the grid on very large desktops to bound the number of retained drawings.
                double pitch = Math.Max(Pitch, Math.Max(w / 128, h / 80));
                rows = Math.Max(1, (int)Math.Round(h / pitch));
                columns = new Column[Math.Max(1, (int)Math.Round(w / pitch))];
                spacing = h / rows;
                for (int i = 0; i < columns.Length; i++)
                {
                    var column = new Column { X = (i + 0.5) * w / columns.Length };
                    columns[i] = column;
                    visuals.Add(column.Art);
                }
                foreach (var column in previous)
                {
                    foreach (var cell in column.Cells)
                        Land(column.X * w / oldWidth, cell.Palette);
                }
            }

            int Index(double x)
            {
                return Math.Max(0, Math.Min(columns.Length - 1, (int)(x * columns.Length / width)));
            }

            double Floor(int row)
            {
                return height - (row + 0.5) * spacing;
            }

            internal double LandingY(double x)
            {
                var cells = columns[Index(x)].Cells;
                return cells.Count == 0 ? Floor(0) : cells[cells.Count - 1].Y - spacing;
            }

            internal void Land(double x, int palette)
            {
                if (Full)
                    return;
                int index = Index(x);
                // Spill into the nearest open column when a stack reaches the top.
                for (int distance = 0; distance < columns.Length; distance++)
                {
                    if (
                        TryLand(index - distance, palette)
                        || (distance > 0 && TryLand(index + distance, palette))
                    )
                        return;
                }
            }

            bool TryLand(int index, int palette)
            {
                if (index < 0 || index >= columns.Length)
                    return false;
                var column = columns[index];
                var cells = column.Cells;
                if (cells.Count >= rows)
                    return false;
                cells.Add(
                    new Cell
                    {
                        Palette = palette,
                        Y = cells.Count == 0 ? Floor(0) : cells[cells.Count - 1].Y - spacing,
                    }
                );
                column.Dirty = true;
                Count++;
                return true;
            }

            internal void Step(double dt, Point? pointer, Point? previous)
            {
                Moving = false;
                foreach (var column in columns)
                {
                    var cells = column.Cells;
                    if (column.Moving)
                    {
                        column.Moving = false;
                        for (int i = 0; i < cells.Count; i++)
                        {
                            var cell = cells[i];
                            double floor = Floor(i);
                            if (cell.Y == floor && cell.Speed == 0)
                                continue;
                            column.Moving |= Settle(cell, floor, dt);
                            column.Dirty = true;
                        }
                    }
                    if (pointer.HasValue && cells.Count > 0)
                        Sweep(column, pointer.Value, previous ?? pointer.Value);
                    Moving |= column.Moving;
                    if (column.Dirty && !sceneCovered)
                        Redraw(column);
                }
            }

            static bool Settle(Cell cell, double floor, double elapsed)
            {
                // Short substeps keep the rebound small even when a rendering tick is late.
                while (elapsed > 0)
                {
                    double dt = Math.Min(1.0 / 120, elapsed);
                    elapsed -= dt;
                    cell.Y += (cell.Speed + Gravity * dt * 0.5) * dt;
                    cell.Speed += Gravity * dt;
                    if (cell.Y < floor)
                        continue;
                    cell.Y = floor;
                    if (cell.Speed < 95)
                    {
                        cell.Speed = 0;
                        return false;
                    }
                    cell.Speed = -Math.Min(140, cell.Speed * 0.2);
                }
                return true;
            }

            void Sweep(Column column, Point end, Point start)
            {
                if (
                    column.X < Math.Min(start.X, end.X) - Radius
                    || column.X > Math.Max(start.X, end.X) + Radius
                )
                    return;
                var cells = column.Cells;
                for (int i = cells.Count - 1; i >= 0; i--)
                {
                    var cell = cells[i];
                    var center = new Point(column.X, cell.Y);
                    Vector away = OffsetFromPath(center, start, end);
                    if (away.LengthSquared > Radius * Radius)
                        continue;
                    Scatter(center, away, cell.Palette);
                    cells.RemoveAt(i);
                    Count--;
                    column.Moving = column.Dirty = true;
                }
            }

            void Redraw(Column column)
            {
                double size = Math.Min(width / columns.Length, spacing);
                using (var dc = column.Art.RenderOpen())
                    foreach (var cell in column.Cells)
                        dc.DrawImage(
                            GiftWrapping.Get(cell.Palette),
                            new Rect(column.X - size / 2, cell.Y - size / 2, size, size)
                        );
                column.Dirty = false;
            }
        }
    }
}
