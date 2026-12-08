using Android.Content;
using Android.Graphics;
using Android.Util;
using Android.Views;
using AndroidX.RecyclerView.Widget;

namespace com.aa.tvshows.Helper
{
    /// <summary>
    /// A horizontal row's card list (item_row.xml's row_list). On TV, pressing Left/Right at the
    /// first/last card used to let focus escape the row entirely: Android's default FocusFinder
    /// searches the whole screen geometrically for the nearest focusable view in that direction, and
    /// since there's nothing further inside this row, it usually resolves to a card in the row above or
    /// below - which looked like "scrolling sideways drops you into the next row." This keeps Left/Right
    /// confined to the row: if there's nothing further this way inside it, the key press is simply
    /// absorbed instead of leaking focus out. Up/Down are left untouched so moving between rows still
    /// works normally.
    /// </summary>
    public class BoundedHorizontalRecyclerView : RecyclerView
    {
        public BoundedHorizontalRecyclerView(Context context) : base(context) { }
        public BoundedHorizontalRecyclerView(Context context, IAttributeSet attrs) : base(context, attrs) { }
        public BoundedHorizontalRecyclerView(Context context, IAttributeSet attrs, int defStyle) : base(context, attrs, defStyle) { }

        public override View FocusSearch(View focused, FocusSearchDirection direction)
        {
            if (direction == FocusSearchDirection.Left || direction == FocusSearchDirection.Right)
            {
                // RecyclerView.FocusSearch never returns null at the edge of the row: when nothing is
                // left inside, it falls back to its parent's search and hands back a card in a
                // different row. So accept only a result that is still inside this row, and otherwise
                // keep focus where it is.
                return FocusGuard.KeepOutOfOtherRows(this, focused, base.FocusSearch(focused, direction));
            }
            return base.FocusSearch(focused, direction);
        }
    }

    /// <summary>
    /// The TV home screen's vertical list of rows (fragment_home.xml's home_rows). Whenever anything
    /// inside a row takes focus, that whole row is scrolled so its top sits at the top of this list
    /// (just under the hero, below the list's small top padding). The list clips to its own bounds, so
    /// rows scrolled past the top vanish instead of being drawn over the hero.
    /// </summary>
    public class SnappingRowsRecyclerView : RecyclerView
    {
        public SnappingRowsRecyclerView(Context context) : base(context) { }
        public SnappingRowsRecyclerView(Context context, IAttributeSet attrs) : base(context, attrs) { }
        public SnappingRowsRecyclerView(Context context, IAttributeSet attrs, int defStyle) : base(context, attrs, defStyle) { }

        protected override void OnSizeChanged(int w, int h, int oldw, int oldh)
        {
            base.OnSizeChanged(w, h, oldw, oldh);
            // hard clip: nothing in this list may ever be drawn outside its own rectangle (i.e. over the hero)
            ClipBounds = new Rect(0, 0, w, h);
        }

        // Up/Down between rows is routed here instead of left to Android's geometric focus search,
        // which picks whatever tile is nearest on screen - often a row's "View all" button, or a card
        // that isn't the one that row last had focus on. Rules: Up from a card goes to its row's
        // "View all"; Down from "View all" goes back to that row's remembered card; Up from "View all"
        // and Down from a card go to the remembered card of the previous / next row.
        public override bool DispatchKeyEvent(KeyEvent e)
        {
            if (e.Action == KeyEventActions.Down && (e.KeyCode == Keycode.DpadUp || e.KeyCode == Keycode.DpadDown))
            {
                var focused = FindFocus();
                if (focused != null && RouteVertical(focused, e.KeyCode == Keycode.DpadDown)) return true;
            }
            return base.DispatchKeyEvent(e);
        }

        bool RouteVertical(View focused, bool down)
        {
            // the row item (direct child of this list) that holds the focused view
            View rowView = focused;
            while (rowView != null && rowView.Parent != null && rowView.Parent.Handle != Handle)
            {
                rowView = rowView.Parent as View;
            }
            if (rowView == null || rowView.Parent == null) return false;
            var position = GetChildAdapterPosition(rowView);
            if (position < 0) return false;

            var onViewAll = focused.Id == Resource.Id.row_view_all;
            int target;
            if (onViewAll) target = down ? position : position - 1;
            else if (down) target = position + 1;
            else
            {
                // Up from a card: its row's "View all" button
                var viewAll = rowView.FindViewById<View>(Resource.Id.row_view_all);
                if (viewAll == null) return false;
                viewAll.RequestFocus();
                return true;
            }

            if (target < 0 || target >= (GetAdapter()?.ItemCount ?? 0)) return true; // nothing further: stay put
            FocusRow(target, 0);
            return true;
        }

        void FocusRow(int position, int attempt)
        {
            if (FindViewHolderForAdapterPosition(position) is RowHolder holder)
            {
                holder.FocusRememberedCard();
                return;
            }
            if (attempt >= 4) return;
            // the row was recycled while scrolled off: bring it back, then try again once it is laid out
            ScrollToPosition(position);
            PostDelayed(() => FocusRow(position, attempt + 1), 50);
        }

        public override bool RequestChildRectangleOnScreen(View child, Rect rectangle, bool immediate)
        {
            // Snap the focused row's top to the top of this list, whichever part of the row (title,
            // "View all", a card) took focus.
            var dy = child.Top - PaddingTop;
            if (dy == 0) return false;
            if (immediate) ScrollBy(0, dy); else SmoothScrollBy(0, dy);
            return true;
        }
    }

    /// <summary>
    /// Layout manager for the TV home rows. Keeps a couple of screens' worth of rows laid out on both
    /// sides of the visible area instead of recycling them the moment they scroll away. The row you
    /// are about to move to therefore already exists (so focus can go straight to it), and the row
    /// that has focus is never torn down mid-scroll - which is what made focus briefly jump to the
    /// navigation rail.
    /// </summary>
    public class RowsLayoutManager : LinearLayoutManager
    {
        public RowsLayoutManager(Context context) : base(context) { }

        protected override void CalculateExtraLayoutSpace(RecyclerView.State state, int[] extraLayoutSpace)
        {
            var extra = System.Math.Max(Height, 1) * 2;
            extraLayoutSpace[0] = extra;
            extraLayoutSpace[1] = extra;
        }
    }

    /// <summary>
    /// A side-by-side pane's own vertical list (the genre list on GenresActivity's TV layout, to the
    /// left of the poster grid). Pressing Down at the bottom of this list used to let focus escape into
    /// the grid next to it, for the same reason as BoundedHorizontalRecyclerView above - the system
    /// just finds the nearest focusable view in that general direction once this list runs out of
    /// items. This confines Up/Down to the list itself; Left/Right are left alone so moving across into
    /// the grid pane still works.
    /// </summary>
    public class BoundedVerticalRecyclerView : RecyclerView
    {
        public BoundedVerticalRecyclerView(Context context) : base(context) { }
        public BoundedVerticalRecyclerView(Context context, IAttributeSet attrs) : base(context, attrs) { }
        public BoundedVerticalRecyclerView(Context context, IAttributeSet attrs, int defStyle) : base(context, attrs, defStyle) { }

        public override View FocusSearch(View focused, FocusSearchDirection direction)
        {
            if (direction == FocusSearchDirection.Up || direction == FocusSearchDirection.Down)
            {
                return FocusGuard.KeepInside(this, focused, base.FocusSearch(focused, direction));
            }
            return base.FocusSearch(focused, direction);
        }
    }

    /// <summary>
    /// The season list and episode list on the TV show page. Down at the last item stays put and
    /// Up at the first item goes to <see cref="UpTarget"/> (the My List button) - Android's own search
    /// would otherwise hand focus to whatever happens to be nearest, which could be off screen or
    /// nothing useful. Left/Right (between the two lists) are left alone.
    /// </summary>
    public class DetailListRecyclerView : RecyclerView
    {
        public DetailListRecyclerView(Context context) : base(context) { }
        public DetailListRecyclerView(Context context, IAttributeSet attrs) : base(context, attrs) { }
        public DetailListRecyclerView(Context context, IAttributeSet attrs, int defStyle) : base(context, attrs, defStyle) { }

        public View UpTarget { get; set; }

        public override View FocusSearch(View focused, FocusSearchDirection direction)
        {
            if (direction == FocusSearchDirection.Up || direction == FocusSearchDirection.Down)
            {
                var found = base.FocusSearch(focused, direction);
                if (found != null && FocusGuard.IsInside(this, found)) return found;
                if (direction == FocusSearchDirection.Up && UpTarget != null) return UpTarget;
                return focused;
            }
            return base.FocusSearch(focused, direction);
        }
    }

    static class FocusGuard
    {
        /// <summary>
        /// For a home row: a result inside the row, or outside the whole rows list (the left navigation
        /// rail), is fine; a card in a different row is not, so focus stays where it is.
        /// </summary>
        public static View KeepOutOfOtherRows(RecyclerView row, View focused, View found)
        {
            if (found == null) return focused;
            if (IsInside(row, found)) return found;
            RecyclerView rowsList = null;
            var parent = row.Parent;
            while (parent != null)
            {
                if (parent is RecyclerView rv) { rowsList = rv; break; }
                parent = parent.Parent;
            }
            if (rowsList != null && IsInside(rowsList, found)) return focused;
            return found;
        }

        public static bool IsInside(ViewGroup container, View view)
        {
            var parent = view.Parent;
            while (parent != null)
            {
                if (parent.Handle == container.Handle) return true;
                parent = parent.Parent;
            }
            return false;
        }

        /// <summary>The found view if it lives inside <paramref name="container"/>, otherwise the view that already has focus.</summary>
        public static View KeepInside(ViewGroup container, View focused, View found)
        {
            if (found == null) return focused;
            return IsInside(container, found) ? found : focused;
        }
    }
}
