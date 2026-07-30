# First-run dashboard and navigation fix (0.1.7)

The 0.1.6 build compiled successfully but its first-run experience was misleading:

- The Windows Shell flyout was hidden, so the other Phase 1 pages were not discoverable.
- The Dashboard title appeared both in the Shell navigation bar and inside the page.
- An empty local plan was generated automatically, which looked like a broken planner.
- Empty `CollectionView` controls reserved fixed space and made the page appear unfinished.
- Life Balance displayed only `--` without telling the user what data was required.

Version 0.1.7 changes the first-run flow:

1. Windows displays a locked navigation sidebar.
2. Mobile retains a standard flyout menu.
3. Dashboard provides direct actions for Brain Dump, Tasks, Goals, and Habits.
4. No daily plan is generated until a task or habit exists.
5. Empty plan, habit, goal, and balance states explain the next action.
6. Dashboard item lists use `BindableLayout` inside the page scroll view instead of fixed-height nested collections.

The floating icon strip shown over the navigation bar while debugging is Visual Studio's XAML Live Visual Tree/Hot Reload adornment. It is not part of the application and is absent in a normal packaged run.
