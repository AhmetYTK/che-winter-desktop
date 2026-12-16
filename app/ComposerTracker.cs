using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WinterOverlay
{
    public static partial class Program
    {
        // Geometry-only UI Automation worker. No screenshots, text patterns or keyboard hooks.
        internal sealed class ComposerTracker : IDisposable
        {
            sealed class Request
            {
                public IntPtr Handle;
                public Rect Client;
            }

            public sealed class Result
            {
                public IntPtr Handle;
                public Rect Client,
                    Bounds;
                public DateTime At;
                public string Status;
            }

            volatile Request request = new Request();
            volatile Result latest;
            readonly object gate = new object();
            readonly Dispatcher dispatcher;
            readonly Action changed;
            int pending,
                revision,
                geometryPending;
            public Result Latest
            {
                get { return latest; }
            }

            void NotifyChange()
            {
                if (stopping || Interlocked.Exchange(ref pending, 1) != 0)
                    return;
                dispatcher.BeginInvoke(
                    DispatcherPriority.Render,
                    new Action(
                        delegate
                        {
                            Interlocked.Exchange(ref pending, 0);
                            if (!stopping)
                                changed();
                        }
                    )
                );
            }

            void GeometryChanged()
            {
                Interlocked.Exchange(ref geometryPending, 1);
                wake.Set();
            }

            readonly AutoResetEvent wake = new AutoResetEvent(false);
            volatile bool stopping;
            readonly Thread worker;
            public volatile bool Background;
            AutomationElement root,
                observedEdit,
                observedBox;
            string status = "Pencere bilgisi alınamadı";
            bool fieldOnly;

            bool ValidMeasurement(Rect field, Rect box, Rect client)
            {
                return fieldOnly
                    ? field == box && Eligible(field, client)
                    : PlausibleBox(field, box, client);
            }

            StructureChangedEventHandler structureHandler;
            AutomationPropertyChangedEventHandler propertyHandler;
            AutomationEventHandler layoutHandler;

            public ComposerTracker(Dispatcher ui, Action onChanged)
            {
                dispatcher = ui;
                changed = onChanged;
                worker = new Thread(Loop);
                worker.IsBackground = true;
                worker.SetApartmentState(ApartmentState.MTA);
                worker.Start();
            }

            public void SetTarget(IntPtr h, Rect client)
            {
                lock (gate)
                {
                    request = new Request { Handle = h, Client = client };
                    revision++;
                    latest = null;
                }
                wake.Set();
            }

            public void Dispose()
            {
                stopping = true;
                wake.Set();
            } // never block the UI on a provider

            void DetachObserved()
            {
                try
                {
                    if (observedBox != null)
                        Automation.RemoveAutomationEventHandler(
                            AutomationElement.LayoutInvalidatedEvent,
                            observedBox,
                            layoutHandler
                        );
                }
                catch { }
                try
                {
                    if (observedEdit != null)
                        Automation.RemoveAutomationPropertyChangedEventHandler(
                            observedEdit,
                            propertyHandler
                        );
                }
                catch { }
                try
                {
                    if (observedBox != null && !object.ReferenceEquals(observedBox, observedEdit))
                        Automation.RemoveAutomationPropertyChangedEventHandler(
                            observedBox,
                            propertyHandler
                        );
                }
                catch { }
                observedEdit = observedBox = null;
            }

            void Detach()
            {
                DetachObserved();
                try
                {
                    if (root != null)
                        Automation.RemoveStructureChangedEventHandler(root, structureHandler);
                }
                catch { }
                root = null;
            }

            void Observe(AutomationElement edit, AutomationElement box)
            {
                if (Equals(edit, observedEdit) && Equals(box, observedBox))
                    return;
                DetachObserved();
                observedEdit = edit;
                observedBox = box;
                try
                {
                    if (box != null)
                        Automation.AddAutomationEventHandler(
                            AutomationElement.LayoutInvalidatedEvent,
                            box,
                            TreeScope.Subtree,
                            layoutHandler
                        );
                }
                catch { }
                foreach (
                    AutomationElement e in (
                        object.ReferenceEquals(edit, box) ? new[] { edit } : new[] { edit, box }
                    )
                )
                    try
                    {
                        if (e != null)
                            Automation.AddAutomationPropertyChangedEventHandler(
                                e,
                                TreeScope.Element,
                                propertyHandler,
                                AutomationElement.BoundingRectangleProperty,
                                AutomationElement.IsOffscreenProperty,
                                AutomationElement.IsEnabledProperty
                            );
                    }
                    catch { }
            }

            void Loop()
            {
                structureHandler = delegate
                {
                    if (!stopping)
                        wake.Set();
                };
                layoutHandler = delegate
                {
                    if (!stopping)
                        GeometryChanged();
                };
                // A preview can emit a transient offscreen/disabled notification.
                // Re-read geometry and visibility before deciding whether to hide.
                propertyHandler = delegate
                {
                    if (!stopping)
                        GeometryChanged();
                };
                int followUps = 0;
                IntPtr previous = IntPtr.Zero;
                DateTime lastScan = DateTime.MinValue;
                try
                {
                    while (!stopping)
                    {
                        Request r = request;
                        if (r.Handle == IntPtr.Zero)
                        {
                            if (root != null)
                                Detach();
                            previous = IntPtr.Zero;
                            lastScan = DateTime.MinValue;
                            wake.WaitOne();
                            continue;
                        }
                        // Coalesce event bursts (attachments, streamed replies, line wrapping).
                        // Geometry events take priority over unrelated subtree churn.
                        bool geometry = Interlocked.Exchange(ref geometryPending, 0) != 0;
                        if (latest != null)
                            Thread.Sleep(geometry ? 5 : (Background ? 60 : 12));
                        if (stopping)
                            break;
                        int snapshot;
                        lock (gate)
                        {
                            r = request;
                            snapshot = revision;
                        }
                        if (r.Handle == IntPtr.Zero)
                            continue;
                        Rect box = Rect.Empty;
                        try
                        {
                            if (previous != r.Handle || root == null)
                            {
                                Detach();
                                previous = r.Handle;
                                lastScan = DateTime.MinValue;
                                root = AutomationElement.FromHandle(r.Handle);
                                if (root != null)
                                    try
                                    {
                                        Automation.AddStructureChangedEventHandler(
                                            root,
                                            TreeScope.Subtree,
                                            structureHandler
                                        );
                                    }
                                    catch { }
                            }
                            if (root != null)
                            {
                                // Cached accessibility elements: cheap geometry reads, no tree walk on each event.
                                if (observedEdit != null && observedBox != null)
                                {
                                    try
                                    {
                                        Rect field = Bounds(observedEdit),
                                            candidate = Bounds(observedBox);
                                        if (
                                            observedEdit.Current.IsEnabled
                                            && ValidMeasurement(field, candidate, r.Client)
                                        )
                                            box = candidate;
                                    }
                                    catch { }
                                }
                                if (
                                    (DateTime.UtcNow - lastScan).TotalMilliseconds
                                    >= (box.IsEmpty ? 400 : 4000)
                                )
                                {
                                    lastScan = DateTime.UtcNow;
                                    AutomationElement edit,
                                        container;
                                    box = FindBox(root, r.Client, out edit, out container);
                                    Observe(edit, container);
                                }
                            }
                            // An attachment can move the editor and its toolbar in separate
                            // layout passes. Keep the same visual until a replacement is ready.
                            var prior = latest;
                            if (!box.IsEmpty && (prior == null || prior.Bounds != box))
                            {
                                for (int attempt = 0; attempt < 3; attempt++)
                                {
                                    Thread.Sleep(12);
                                    if (stopping)
                                        break;
                                    Rect next = Bounds(observedBox);
                                    if (
                                        !observedEdit.Current.IsEnabled
                                        || !ValidMeasurement(Bounds(observedEdit), next, r.Client)
                                    )
                                    {
                                        box = Rect.Empty;
                                        break;
                                    }
                                    if (box == next)
                                        break;
                                    box = next;
                                }
                                if (stopping)
                                    break;
                                followUps = 2;
                            }
                            if (
                                box.IsEmpty
                                && prior != null
                                && !prior.Bounds.IsEmpty
                                && observedEdit != null
                            )
                            {
                                Thread.Sleep(24);
                                Rect next = Bounds(observedBox);
                                if (
                                    observedEdit.Current.IsEnabled
                                    && ValidMeasurement(Bounds(observedEdit), next, r.Client)
                                )
                                    box = next;
                                followUps = 2;
                            }
                        }
                        catch
                        {
                            status = "Erişilebilirlik bilgisi alınamadı";
                            box = Rect.Empty;
                            Detach();
                            previous = IntPtr.Zero;
                            lastScan = DateTime.MinValue;
                        }
                        lock (gate)
                        {
                            if (snapshot != revision || !object.ReferenceEquals(r, request))
                                continue;
                            latest = new Result
                            {
                                Handle = r.Handle,
                                Client = r.Client,
                                Bounds = box,
                                At = DateTime.UtcNow,
                                Status =
                                    box.IsEmpty && observedEdit != null ? "Kutu değişiyor" : status,
                            };
                        }
                        NotifyChange();
                        // Low-rate fallback for providers that omit accessibility events.
                        if (followUps > 0 && !Background)
                        {
                            // Two bounded checks catch delayed thumbnail layout without
                            // adding a permanent animation or screenshot loop.
                            wake.WaitOne(followUps-- == 2 ? 35 : 85);
                        }
                        else
                            wake.WaitOne(Background ? 1000 : (box.IsEmpty ? 600 : 200));
                    }
                }
                finally
                {
                    Detach();
                }
            }

            static Rect Bounds(AutomationElement e)
            {
                return e.Current.IsOffscreen ? Rect.Empty : e.Current.BoundingRectangle;
            }

            static bool Inside(Rect inner, Rect outer)
            {
                return !inner.IsEmpty
                    && !outer.IsEmpty
                    && inner.Width > 0
                    && inner.Height > 0
                    && outer.Contains(inner);
            }

            static bool PromptId(string id)
            {
                id = (id ?? "").ToLowerInvariant();
                return id == "prompt-textarea"
                    || id == "composer-input"
                    || id == "chat-input"
                    || id == "chatgpt-composer";
            }

            static bool Eligible(Rect field, Rect client)
            {
                return Inside(field, client)
                    && field.Width >= Math.Min(210, client.Width * 0.28)
                    && field.Height >= 12
                    && field.Height <= client.Height * 0.58
                    && field.Bottom >= client.Y + client.Height * 0.38
                    && Math.Abs(field.X + field.Width / 2 - (client.X + client.Width / 2))
                        <= client.Width * 0.29;
            }

            static bool PlausibleBox(Rect field, Rect b, Rect client)
            {
                // Inline toolbars occupy horizontal space. Do not require a second row.
                return Eligible(field, client)
                    && Inside(field, b)
                    && Inside(b, client)
                    && b.Width <= client.Width * 0.99
                    && b.Height <= client.Height * 0.70
                    && b.Width - field.Width <= Math.Min(520, client.Width * 0.50)
                    && b.Bottom - field.Bottom <= client.Height * 0.24
                    && (b.Height - field.Height >= 6 || b.Width - field.Width >= 32);
            }

            static int VisibleButtons(AutomationElement parent, Rect bounds)
            {
                var buttons = parent.FindAll(
                    TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)
                );
                int count = 0;
                foreach (AutomationElement button in buttons)
                {
                    Rect r = Bounds(button);
                    if (Inside(r, bounds) && ++count == 2)
                        break;
                }
                return count;
            }

            Rect FindBox(
                AutomationElement root,
                Rect client,
                out AutomationElement edit,
                out AutomationElement box
            )
            {
                edit = null;
                box = null;
                fieldOnly = false;
                var filter = new OrCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
                    new PropertyCondition(
                        AutomationElement.ControlTypeProperty,
                        ControlType.Document
                    ),
                    new PropertyCondition(
                        AutomationElement.AutomationIdProperty,
                        "prompt-textarea"
                    ),
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "composer-input"),
                    new PropertyCondition(AutomationElement.AutomationIdProperty, "chat-input"),
                    new PropertyCondition(
                        AutomationElement.AutomationIdProperty,
                        "chatgpt-composer"
                    )
                );
                var candidates = root.FindAll(TreeScope.Descendants, filter);
                if (candidates.Count > 80)
                {
                    status = "Çok fazla aday alan var";
                    return Rect.Empty;
                }
                var known = new List<AutomationElement>();
                var other = new List<AutomationElement>();
                foreach (AutomationElement e in candidates)
                {
                    try
                    {
                        if (
                            !Eligible(Bounds(e), client)
                            || !e.Current.IsEnabled
                            || e.Current.IsPassword
                        )
                            continue;
                        if (PromptId(e.Current.AutomationId))
                            known.Add(e);
                        else if (
                            e.Current.ControlType == ControlType.Edit
                            || (
                                e.Current.ControlType == ControlType.Document
                                && e.Current.HasKeyboardFocus
                            )
                        )
                            other.Add(e);
                    }
                    catch (ElementNotAvailableException) { }
                }
                // A unique known prompt takes precedence over unrelated edit fields.
                var pool = known.Count > 0 ? known : other;
                if (pool.Count == 0)
                {
                    status =
                        candidates.Count == 0
                            ? "Giriş alanı bulunamadı"
                            : "Uygun alan yok · mesaj kutusuna tıkla";
                    return Rect.Empty;
                }
                if (pool.Count != 1)
                {
                    status = "Birden fazla olası kutu var";
                    return Rect.Empty;
                }
                var candidate = pool[0];
                Rect field = Bounds(candidate);
                var walker = TreeWalker.RawViewWalker;
                var parent = walker.GetParent(candidate);
                for (int i = 0; i < 10 && parent != null; i++, parent = walker.GetParent(parent))
                {
                    if (Automation.Compare(parent, root))
                        break;
                    Rect b = Bounds(parent);
                    if (!PlausibleBox(field, b, client))
                        continue;
                    int buttons = VisibleButtons(parent, b);
                    if (buttons == 0 || (known.Count == 0 && buttons < 2))
                        continue;
                    edit = candidate;
                    box = parent;
                    status =
                        known.Count > 0
                            ? "Sohbet kutusu doğrulandı"
                            : "Kutu ve düğmeler doğrulandı";
                    return b;
                }
                // Some providers expose only the editable region. Outline that region
                // without extrapolating the size or position of an invisible parent.
                if (known.Count == 1 && Eligible(field, client))
                {
                    edit = box = candidate;
                    fieldOnly = true;
                    status = "Yalnızca yazı alanı doğrulandı";
                    return field;
                }
                status = "Kutu sınırı doğrulanamadı";
                return Rect.Empty;
            }
        }
    }
}
