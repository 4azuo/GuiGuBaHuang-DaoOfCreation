using MOD_rLvJjS.Helper;
using MOD_rLvJjS.Object;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using static MOD_rLvJjS.Helper.ForgeUIHelper;

namespace MOD_rLvJjS.Mod
{
    /// <summary>
    /// The Art Library window (UICustom1): the arts of the Fouru website's library browsed in the game, opened by
    /// "Art library" of page 1 (drafts). Three lists: all arts / the player's own (with the hidden ones) / the ones the
    /// player liked; search by name or effect, filters (kind, element, pattern, status, realm) with the number of arts of
    /// each value (GET /arts/facets, once a search is listed), order (new, liked, copied, points), pages of 24.
    /// The selected art: its effect plays, its design is described (its code is read from the art's page, not counted as
    /// a copy); "Learn" makes it a draft (GET /arts/{id}/code, counted: SkillForgeEvent.Library's Download), forged as
    /// any draft with its price; "Like" / "Unlike" (not one's own); the player's own art: name, description, hide / show,
    /// delete (PATCH / DELETE), "Update design": the draft selected in Dao Insight when the library was opened becomes its
    /// design (PATCH with the code; its id, likes and copies kept). The account is linked when the window is opened (WithAccount: in the browser, no window
    /// describing it); the calls run on a thread, one at a time, their answers applied on the main thread. "Back" opens
    /// Dao Insight again on its drafts.
    /// </summary>
    public partial class SkillForgeEvent
    {
        public static UICustom1 LibraryWindow { get; private set; }
        /// <summary>The search, the arts of the page shown, a next page exists, the selected art (-1: none).</summary>
        public static ArtFilter LibraryFilter { get; private set; } = new ArtFilter();
        public static List<ArtItem> LibraryArts { get; private set; } = new List<ArtItem>();
        public static bool LibraryMore { get; private set; }
        public static int LibrarySelected { get; private set; } = -1;
        /// <summary>The lists of the window: all arts, the player's own, the ones the player liked.</summary>
        public const int LIB_TAB_ALL = 0, LIB_TAB_MINE = 1, LIB_TAB_LIKED = 2;
        public static int LibraryTab { get; private set; }
        /// <summary>The list of the player's own arts is shown.</summary>
        public static bool LibraryMineTab => LibraryTab == LIB_TAB_MINE;
        /// <summary>The numbers of arts of each filter value for the search shown (null: not asked or not answered).</summary>
        public static ArtFacets LibraryFacets { get; private set; }
        /// <summary>The draft of Dao Insight a design update sends (selected there when the library was opened; null: none).</summary>
        public static ForgeDraft LibraryDraft { get; set; }
        /// <summary>The selected art was liked by the player / is the player's (from its page).</summary>
        public static bool LibraryLiked { get; private set; }
        public static bool LibraryMine { get; private set; }
        /// <summary>A call of the window waits for its answer.</summary>
        public static bool LibraryBusy => _libBusy;
        /// <summary>No call waits and none is to be made (the numbers of the filters included: tests).</summary>
        public static bool LibraryIdle => !_libBusy && _libQueuedPage == 0 && !_libQueuedView && !_libFacetsWanted;
        /// <summary>The last answer of a call of the window but the numbers of the filters (tests).</summary>
        public static ArtLibraryAnswer LastLibraryAnswer { get; private set; }

        private static volatile bool _libBusy;
        private static readonly ConcurrentQueue<Action> _libArrived = new ConcurrentQueue<Action>();
        private static bool _backToDrafts;
        private static float _ll, _lr, _lt, _lb;
        private static readonly List<UIItemButton> _libRows = new List<UIItemButton>();
        /// <summary>The lists (LIB_TAB_*), left of the window.</summary>
        public static UISideRail LibraryRail { get; private set; }
        private static UIItemInput _libSearch, _libName, _libDesc;
        private static UIItemSelect _libKind, _libElement, _libPattern, _libStatus, _libRealm, _libSort;
        private static UIItemText _libInfo, _libPage, _libNameLabel, _libDescLabel;
        private static UIItemButton _libSave, _libHide, _libDelete, _libLike, _libDesign, _libLearn, _libPrev, _libNext;
        /// <summary>The filters of the window: their select, group of the numbers, values and names.</summary>
        private static readonly List<(UIItemSelect select, string group, string[] values, string[] names, string allKey)> _libFilters =
            new List<(UIItemSelect, string, string[], string[], string)>();
        private static UIItemImage _libGlow;
        private static bool _libLoading;

        // ------------------------------------------------------------------ open / close

        /// <summary>"Art library" of page 1: the account linked (browser) when it is not, then the window. True: opened now.</summary>
        public static bool ClickLibrary()
        {
            if (Instance == null) return false;
            if (FouruWebsite.Account.IsOpen && !CallsOn()) return false;
            return WithAccount(() => { OpenLibrary(); return true; }, "doc_lib_err_link_stopped");
        }

        /// <summary>Opens the Art Library window (Dao Insight closed; "Back" opens it again on its drafts).</summary>
        public static void OpenLibrary()
        {
            var drafts = Instance?.Drafts;
            LibraryDraft = drafts != null && SelectedDraft >= 0 && SelectedDraft < drafts.Count ? drafts[SelectedDraft] : null;
            CloseWindow();
            CloseFusion();
            CloseLibrary(false);
            LibraryFilter = new ArtFilter();
            LibraryTab = LIB_TAB_ALL;
            UICustom1.WhenFree(BuildLibrary);
        }

        /// <summary>Closes the window; <paramref name="back"/>: Dao Insight opened again on its drafts.</summary>
        public static void CloseLibrary(bool back)
        {
            if (LibraryWindow != null)
            {
                Preview?.Dispose();
                Preview = null;
                var w = LibraryWindow;
                LibraryWindow = null;
                if (UIHelper.IsAlive(w)) w.Dispose();
            }
            LibraryArts.Clear();
            LibrarySelected = -1;
            _libQueuedPage = 0;
            _libQueuedView = false;
            _libFacetsWanted = false;
            LibraryFacets = null;
            if (back && Instance != null)
            {
                _backToDrafts = true;
                OpenWindow();
            }
        }

        /// <summary>After BuildWindow: the drafts listed (back from the library), the draft learnt last selected.</summary>
        private static void BackToDrafts()
        {
            if (!_backToDrafts) return;
            _backToDrafts = false;
            ShowDrafts(true);
            var i = LastDownloadedDraft == null ? -1 : Instance.Drafts.IndexOf(LastDownloadedDraft);
            if (i < 0) return;
            ShowPage(i / PageSize);
            Select(i % PageSize);
        }

        private static void BuildLibrary()
        {
            var ui = LibraryWindow = new UICustom1(GameTool.LS("doc_web_title"), GameTool.LS("doc_lib_back"), () => CloseLibrary(true));
            _ll = ui.Columns[ui.FirstCol];
            _lr = ui.Columns[ui.LastCol];
            _lt = ui.Rows[ui.FirstRow] + ForgeLook.TOP_UP;
            _lb = ui.Rows[ui.LastRow];
            _libRows.Clear();
            _libFilters.Clear();
            var brown = new Color(0.35f, 0.24f, 0.13f);

            // the three lists in a rail left of the window
            var tabKeys = new[] { "doc_lib_tab_all", "doc_lib_tab_mine", "doc_lib_tab_liked" };
            LibraryRail = ForgeLook.Rail(ui, GameTool.LS("doc_web_title"), tabKeys.Select(k => GameTool.LS(k)), ShowLibraryTab);

            // the cards under the list and the art
            ForgeLook.Card(ui, _ll, _lt - 20f, 330f, _lt - 20f - (_lb + 68f));
            ForgeLook.Card(ui, _lr - 402f, _lt - 20f, 402f, _lt - 20f - (_lb + 68f));
            // column 1: search, order, the arts of the page
            var listX = _ll + 165f;
            _libSearch = ui.AddInput(listX - 45f, _lt - 40f, "").Size(210f, 30f);
            _libSearch.Item.characterLimit = ArtLibrary.MAX_SEARCH;
            ui.AddButton(listX + 108f, _lt - 40f, () => SearchLibrary(), GameTool.LS("doc_skillforge_search")).Size(84f, 32f).Align(TextAnchor.MiddleCenter);
            _libSort = ui.AddSelect(listX, _lt - 76f, ArtLibrary.SORTS.Select(s => GameTool.LS($"doc_lib_sort_{s}")).ToArray(), 0).Size(300f, 30f);
            _libSort.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((x, v) => { LibraryFilter.Sort = ArtLibrary.SORTS[(int)v]; LoadLibrary(1); }) });

            const float rowH = 33f;
            var firstY = _lt - 116f;
            var rows = Math.Max(5, Math.Min(ArtLibrary.PAGE_SIZE, (int)((firstY - (_lb + 118f)) / rowH) + 1));
            _libGlow = UIGlowHelper.Add(ui, 310f, 37f);
            for (var i = 0; i < rows; i++)
            {
                var index = i;
                _libRows.Add(ForgeLook.Flat(ui.AddButton(listX, firstY - i * rowH, () => SelectArt(index), ""), 300f, 30f));
            }
            var navY = firstY - rows * rowH - 4f;
            _libPrev = ui.AddButton(listX - 115f, navY, () => LoadLibrary(LibraryFilter.Page - 1), "<").Size(60f, 30f).Align(TextAnchor.MiddleCenter);
            _libPrev.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => !_libBusy && LibraryFilter.Page > 1) });
            _libPage = ui.AddText(listX, navY, "");
            _libPage.Align(TextAnchor.MiddleCenter).Format(Color.black, 13);
            _libPage.Item.Size(160f, 30f);
            _libNext = ui.AddButton(listX + 115f, navY, () => LoadLibrary(LibraryFilter.Page + 1), ">").Size(60f, 30f).Align(TextAnchor.MiddleCenter);
            _libNext.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => !_libBusy && LibraryMore) });

            // column 2: the filters, the preview of the selected art's effect
            var fx = _ll + 418f;
            _libKind = LibraryFilterSelect(ui, fx, _lt - 40f, "kind", ArtLibrary.KINDS, "doc_lib_all_kinds", ArtLibrary.KINDS.Select(k => TypeName(ArtLibrary.MartialTypeOf(k))));
            _libElement = LibraryFilterSelect(ui, fx + 145f, _lt - 40f, "element", ArtLibrary.ELEMENTS, "doc_lib_all_elements", ArtLibrary.ELEMENTS.Select(e => GameTool.LS($"doc_lib_el_{e}")));
            _libPattern = LibraryFilterSelect(ui, fx + 290f, _lt - 40f, "pattern", ArtLibrary.PATTERNS, "doc_lib_all_patterns", ArtLibrary.PATTERNS.Select(p => GameTool.LS($"doc_skillforge_pattern_{p.ToLowerInvariant()}")));
            _libStatus = LibraryFilterSelect(ui, fx, _lt - 76f, "status", ArtLibrary.STATUSES, "doc_lib_all_statuses", ArtLibrary.STATUSES.Select(s => GameTool.LS($"doc_skillforge_status_{s.ToLowerInvariant()}")));
            var realms = Enumerable.Range(1, ArtLibrary.MAX_REALM).ToArray();
            _libRealm = LibraryFilterSelect(ui, fx + 145f, _lt - 76f, "realm", realms.Select(r => r.ToString()).ToArray(), "doc_lib_all_realms", realms.Select(r => LocalTextHelper.LSF("doc_lib_realm_n", r)));
            var size = Math.Max(160f, Math.Min(430f, (_lt - 110f) - (_lb + 80f)));
            Preview = new EffectPreview(ui.UI.canvas.transform, new Vector2(_ll + 563f, _lt - 110f - size / 2f), size);

            // column 3: the art, its author's changes (the player's own art only)
            _libInfo = ui.AddText(_lr - 200f, _lt - 200f, "");
            _libInfo.Align(TextAnchor.UpperLeft, VerticalWrapMode.Truncate, HorizontalWrapMode.Wrap).Format(Color.black, 14);
            _libInfo.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => Preview?.Tick()) });
            _libNameLabel = ui.AddText(_lr - 355f, _lb + 215f, "");
            _libNameLabel.Align(TextAnchor.MiddleRight).Format(brown, 14);
            _libNameLabel.Item.Size(70f, 30f);
            _libNameLabel.Set(GameTool.LS("doc_lib_name"));
            _libName = ui.AddInput(_lr - 160f, _lb + 215f, "").Size(300f, 30f);
            _libName.Item.characterLimit = ArtUpload.MAX_NAME;
            _libDescLabel = ui.AddText(_lr - 355f, _lb + 165f, "");
            _libDescLabel.Align(TextAnchor.MiddleRight).Format(brown, 14);
            _libDescLabel.Item.Size(70f, 30f);
            _libDescLabel.Set(GameTool.LS("doc_lib_desc"));
            _libDesc = ui.AddInput(_lr - 160f, _lb + 160f, "").Size(300f, 62f);
            _libDesc.Item.lineType = UnityEngine.UI.InputField.LineType.MultiLineNewline;
            _libDesc.Item.characterLimit = ArtUpload.MAX_DESC;
            _libDesc.Item.textComponent.alignment = TextAnchor.UpperLeft;
            _libDesc.Item.textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;
            _libSave = ui.AddButton(_lr - 325f, _lb + 100f, () => ClickSaveArt(), GameTool.LS("doc_lib_save")).Size(118f, 34f).Align(TextAnchor.MiddleCenter);
            _libHide = ui.AddButton(_lr - 200f, _lb + 100f, () => ClickHideArt(), "").Size(118f, 34f).Align(TextAnchor.MiddleCenter);
            _libDelete = ui.AddButton(_lr - 75f, _lb + 100f, () => ClickDeleteArt(), GameTool.LS("doc_lib_delete")).Size(118f, 34f).Align(TextAnchor.MiddleCenter);
            foreach (var b in new[] { _libSave, _libDelete })
                b.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => !_libBusy && LibraryMine && SelectedArt != null) });
            _libHide.SetWork(new UIItemWork
            {
                EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => !_libBusy && LibraryMine && SelectedArt != null),
                UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => ((UIItemButton)x).Set(GameTool.LS(SelectedArt?.Hidden == true ? "doc_lib_show" : "doc_lib_hide"))),
            });

            // the bottom: open a copied link, like, learn
            ui.AddButton(_ll + 110f, _lb + 40f, () => ClickDownload(), GameTool.LS("doc_lib_paste")).Size(200f, 38f).Align(TextAnchor.MiddleCenter)
                .SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => !Downloading) });
            _libLike = ui.AddButton(_lr - 350f, _lb + 40f, () => ClickLikeArt(), "").Size(200f, 38f).Align(TextAnchor.MiddleCenter);
            _libLike.SetWork(new UIItemWork
            {
                EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => !_libBusy && SelectedArt != null && !LibraryMine && SelectedArt.Detailed),
                UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => ((UIItemButton)x).Set(GameTool.LS(LibraryLiked ? "doc_lib_unlike" : "doc_lib_like"))),
            });
            _libDesign = ui.AddButton(_lr - 350f, _lb + 40f, () => ClickDesignArt(), GameTool.LS("doc_lib_design")).Size(200f, 38f).Align(TextAnchor.MiddleCenter);
            _libDesign.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => !_libBusy && LibraryMine && SelectedArt?.Detailed == true && LibraryDraft != null) });
            _libLearn = ui.AddButton(_lr - 110f, _lb + 40f, () => ClickLearnArt(), GameTool.LS("doc_lib_learn")).Size(200f, 38f).Align(TextAnchor.MiddleCenter);
            _libLearn.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => !Downloading && SelectedArt != null) });
            ui.IsAutoUpdate = true;
            ShowLibraryTab(LIB_TAB_ALL);
            ForgeLook.Theme(WindowTheme.Cultivation);
        }

        private static UIItemSelect LibraryFilterSelect(UICustom1 ui, float x, float y, string group, string[] values, string allKey, IEnumerable<string> names)
        {
            var n = names.ToArray();
            var s = ui.AddSelect(x, y, new[] { GameTool.LS(allKey) }.Concat(n).ToArray(), 0).Size(140f, 30f);
            s.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((item, v) => { if (!_libLoading) SearchLibrary(); }) });
            _libFilters.Add((s, group, values, n, allKey));
            return s;
        }

        /// <summary>The option <paramref name="index"/> of a filter of the window as shown (tests: its number of arts).</summary>
        public static string LibraryFilterText(string group, int index)
        {
            var f = _libFilters.FirstOrDefault(x => x.group == group);
            return f.select?.Selections != null && index >= 0 && index < f.select.Selections.Length ? f.select.Selections[index] : null;
        }

        /// <summary>The numbers of arts after the names of the filter values (none: the names only); an open list is left as it is.</summary>
        private static void ShowFacets(ArtFacets facets)
        {
            LibraryFacets = facets;
            foreach (var (select, group, values, names, allKey) in _libFilters)
            {
                if (select == null || select.IsShownList) continue;
                var labels = new[] { GameTool.LS(allKey) }
                    .Concat(names.Select((name, i) => facets == null ? name : $"{name} ({facets.Count(group, values[i])})")).ToArray();
                if (select.Selections != null && labels.SequenceEqual(select.Selections)) continue;
                var index = select.SelectedIndex;
                select.SetSelections(labels);
                select.SelectIndex(Math.Min(index, labels.Length - 1), true);
            }
            ShowLibraryRows();
        }

        // ------------------------------------------------------------------ the lists

        /// <summary>The selected art of the page (null: none).</summary>
        public static ArtItem SelectedArt => LibrarySelected >= 0 && LibrarySelected < LibraryArts.Count ? LibraryArts[LibrarySelected] : null;

        /// <summary>All arts (false) or the player's own (true), from page 1 (tests).</summary>
        public static void ShowLibraryTab(bool mine) => ShowLibraryTab(mine ? LIB_TAB_MINE : LIB_TAB_ALL);

        /// <summary>A list of the window (LIB_TAB_*), from page 1.</summary>
        public static void ShowLibraryTab(int tab)
        {
            if (LibraryWindow == null) return;
            LibraryTab = tab < LIB_TAB_ALL || tab > LIB_TAB_LIKED ? LIB_TAB_ALL : tab;
            LibraryRail?.Select(LibraryTab);
            SearchLibrary();
        }

        /// <summary>The search and filters of the window as the player set them, from page 1 (<paramref name="text"/>: that text, tests).</summary>
        public static void SearchLibrary(string text = null)
        {
            if (LibraryWindow == null) return;
            if (text != null) _libSearch.Set(text);
            var f = LibraryFilter;
            f.Search = _libSearch.Get()?.ToString();
            f.Kind = Pick(ArtLibrary.KINDS, _libKind);
            f.Element = Pick(ArtLibrary.ELEMENTS, _libElement);
            f.Pattern = Pick(ArtLibrary.PATTERNS, _libPattern);
            f.Status = Pick(ArtLibrary.STATUSES, _libStatus);
            f.Realm = Math.Max(0, Index(_libRealm));
            f.Author = LibraryMineTab ? FouruWebsite.Account.Username : null;
            f.Liked = LibraryTab == LIB_TAB_LIKED;
            ShowFacets(null);
            if (LibraryTab != LIB_TAB_ALL && string.IsNullOrEmpty(FouruWebsite.Account.Username))
            {
                _libFacetsWanted = false;
                ShowLibraryList(new ArtLibraryAnswer { Result = ArtLibraryAnswer.SIGNED_OUT });
                return;
            }
            // the numbers of the filters: asked once the list and its first art are answered (RunQueuedLibrary)
            _libFacetsWanted = true;
            LoadLibrary(1);
        }

        /// <summary>A filter of the window: (index 0: all) its value; set from the tests.</summary>
        public static void SetLibraryFilter(string which, int index)
        {
            var s = which == "kind" ? _libKind : which == "element" ? _libElement : which == "pattern" ? _libPattern : which == "status" ? _libStatus : which == "realm" ? _libRealm : which == "sort" ? _libSort : null;
            if (s == null) return;
            _libLoading = true;
            try { s.SelectIndex(index, true); }
            finally { _libLoading = false; }
            if (which == "sort") return;
            SearchLibrary();
        }

        private static int Index(UIItemSelect s) => s?.Get() is int i ? i : 0;
        private static string Pick(string[] values, UIItemSelect s)
        {
            var i = Index(s);
            return i >= 1 && i <= values.Length ? values[i - 1] : null;
        }

        /// <summary>
        /// Asks the page <paramref name="page"/> of the search; while a call waits, asked when it is answered (the last
        /// search wins: a tab or a filter changed meanwhile is never lost). False: not asked (sync off).
        /// </summary>
        public static bool LoadLibrary(int page)
        {
            if (LibraryWindow == null) return false;
            if (_libBusy)
            {
                _libQueuedPage = page;
                return true;
            }
            var f = LibraryFilter.Clone();
            f.Page = Math.Max(1, Math.Min(ArtLibrary.MAX_PAGE, page));
            var path = ArtLibrary.ListPath(f);
            var asked = LibraryCall("list", account => account.GetJson(path, ArtUpload.WEBSITE_CLIENT), a =>
            {
                if (a.Ok) LibraryFilter.Page = f.Page;
                // a list not answered: no numbers for it either
                else _libFacetsWanted = false;
                ShowLibraryList(a);
            });
            if (asked) SetLibraryInfo(GameTool.LS("doc_lib_loading"));
            else SetLibraryInfo(Paint(BAD, string.Format(GameTool.LS("doc_web_err_sync_off"), FouruWebsite.Account.DisplayName())));
            return asked;
        }

        /// <summary>A page asked while a call waited (0: none).</summary>
        private static int _libQueuedPage;

        private static void ShowLibraryList(ArtLibraryAnswer a)
        {
            if (LibraryWindow == null) return;
            LibraryArts = a.Ok ? a.Arts : new List<ArtItem>();
            LibraryMore = a.Ok && a.More;
            LibrarySelected = -1;
            LibraryMine = false;
            LibraryLiked = false;
            ShowLibraryRows();
            if (LibraryArts.Count > 0)
            {
                SelectArt(0);
                return;
            }
            Preview?.Clear();
            ShowArtEdit();
            SetLibraryInfo(!a.Ok ? Paint(BAD, GameTool.LS(ArtLibrary.TextKey(a.Result)))
                : GameTool.LS(LibraryTab == LIB_TAB_MINE ? "doc_lib_none_mine" : LibraryTab == LIB_TAB_LIKED ? "doc_lib_none_liked" : "doc_lib_none"));
        }

        private static void ShowLibraryRows()
        {
            var glowAt = -1;
            for (var i = 0; i < _libRows.Count; i++)
            {
                var btn = _libRows[i];
                if (i >= LibraryArts.Count) { btn.Active(false); continue; }
                var art = LibraryArts[i];
                var name = art.Hidden ? Paint(LABEL, $"({art.Name})") : art.Name;
                btn.Set($"{Icon(TypeIcon(ArtLibrary.MartialTypeOf(art.Kind)))} {name}  {Paint(GOLD, "+" + art.Likes)}");
                ForgeLook.Choose(btn, i == LibrarySelected, 13);
                if (i == LibrarySelected) glowAt = i;
                btn.Active(true);
            }
            UIGlowHelper.Place(_libGlow, glowAt >= 0 ? _libRows[glowAt] : null, glowAt >= 0);
            _libPage.Set(LibraryFacets == null ? LocalTextHelper.LSF("doc_lib_page", LibraryFilter.Page)
                : LocalTextHelper.LSF("doc_lib_page_total", LibraryFilter.Page, LibraryFacets.Total));
        }

        /// <summary>Selects the art of row <paramref name="index"/>: its effect plays, its page is asked (description, code, liked).</summary>
        public static void SelectArt(int index)
        {
            if (LibraryWindow == null || index < 0 || index >= LibraryArts.Count) return;
            LibrarySelected = index;
            var art = LibraryArts[index];
            LibraryMine = false;
            LibraryLiked = false;
            var e = EffectCatalogHelper.Find(art.EffectPath);
            if (e != null) Preview?.Show(e);
            else Preview?.Clear();
            ShowLibraryRows();
            ShowArtInfo(art, null);
            ShowArtEdit();
            if (art.Detailed) return;
            if (_libBusy)
            {
                // asked once the call waiting is answered (RunQueuedLibrary), for the art selected then
                _libQueuedView = true;
                return;
            }
            var id = art.Id;
            LibraryCall("view", account => account.GetJson(ArtLibrary.ArtPath(id), ArtUpload.WEBSITE_CLIENT), a =>
            {
                var now = SelectedArt;
                if (now == null || now.Id != id) return;
                if (!a.Ok || a.Art == null)
                {
                    SetLibraryInfo(_libInfo.Get() + "\n\n" + Paint(BAD, GameTool.LS(ArtLibrary.TextKey(a.Result))));
                    return;
                }
                LibraryArts[LibrarySelected] = a.Art;
                LibraryLiked = a.Liked;
                LibraryMine = a.Mine;
                ShowLibraryRows();
                ShowArtInfo(a.Art, ForgeDraft.FromCode(a.Art.Code));
                ShowArtEdit();
            });
        }

        /// <summary>The selected art described: its design (DraftInfo) once its code is known, its numbers on the library.</summary>
        private static void ShowArtInfo(ArtItem art, ForgeDraft d)
        {
            var lines = new List<string>();
            if (d != null)
            {
                d.Name = art.Name;
                d.Desc = art.Description;
                lines.Add(DraftInfo(d));
            }
            else
            {
                var type = ArtLibrary.MartialTypeOf(art.Kind);
                lines.Add($"{Icon(TypeIcon(type))} <size=120%><b>{Paint(TITLE, art.Name ?? "-")}</b></size>");
                lines.Add("");
                if (type > 0) lines.Add(Line("jineng", GameTool.LS("doc_skillforge_martial_type"), TypeName(type)));
                lines.Add(Line(ElementIcon(EffectCatalogHelper.Find(art.EffectPath)), GameTool.LS("doc_skillforge_effect_label"), art.EffectName ?? art.EffectPath));
                lines.Add(Line("wuxing", GameTool.LS("doc_skillforge_points"), art.Points.ToString("0.#")));
            }
            lines.Add("");
            lines.Add(Paint(GOLD, LocalTextHelper.LSF("doc_lib_by", art.Author ?? "?")));
            if (art.Realm > 0) lines.Add(Line("jingli", GameTool.LS("doc_lib_realm"), art.Realm));
            lines.Add(Line("shengwang", GameTool.LS("doc_lib_likes"), $"{art.Likes}   {Paint(LABEL, GameTool.LS("doc_lib_copies"))} <b>{art.Copies}</b>"));
            if (art.CreatedAt > 0)
            {
                string Day(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime.ToString("yyyy-MM-dd");
                lines.Add(Paint(LABEL, art.UpdatedAt > 0 ? LocalTextHelper.LSF("doc_lib_dates", Day(art.CreatedAt), Day(art.UpdatedAt)) : Day(art.CreatedAt)));
            }
            if (art.Hidden) lines.Add(Paint(LABEL, GameTool.LS("doc_lib_hidden")));
            if (!art.StillValid) lines.Add(Paint(BAD, GameTool.LS("doc_lib_not_valid")));
            if (LibraryLiked) lines.Add(Paint(GOOD, GameTool.LS("doc_lib_liked")));
            SetLibraryInfo(string.Join("\n", lines));
        }

        /// <summary>The author's fields are shown (the player's own art selected).</summary>
        public static bool LibraryEditShown => _libName?.Item != null && _libName.Item.gameObject.activeSelf;

        /// <summary>The name in the author's field.</summary>
        public static string LibraryEditName => _libName?.Item?.text;

        /// <summary>The text of the right card as drawn lies in its box, above the name to change (the player's own art) (tests).</summary>
        public static bool LibraryInfoInside
        {
            get
            {
                if (_libInfo == null) return false;
                var twin = TextIconHelper.GetTwin(_libInfo.Item);
                var drawn = UIHelper.GetWorldCorners(twin != null && twin.gameObject.activeSelf ? twin.rectTransform : _libInfo.Item.rectTransform);
                var box = UIHelper.GetWorldCorners(_libInfo.Item.rectTransform);
                var scale = Math.Abs(_libInfo.Item.rectTransform.lossyScale.y);
                for (var i = 0; i < 4; i += 2)
                    if (Math.Abs(drawn[i].x - box[i].x) > 2f * scale || Math.Abs(drawn[i].y - box[i].y) > 2f * scale) return false;
                if (twin != null && twin.gameObject.activeSelf && twin.preferredHeight > _libInfo.Item.rectTransform.rect.height + 1f) return false;
                return !_libName.IsActive() || box[0].y >= EdgesY(_libName).x;
            }
        }

        /// <summary>
        /// The text of the right card: down to its bottom, or above the name and the description to change (the player's own
        /// art), its font as large as fits.
        /// </summary>
        private static void SetLibraryInfo(string text)
        {
            var top = _lt - 30f;
            var bottom = LibraryMine && SelectedArt != null ? _lb + 242f : _lb + 76f;
            // the label only: Size would also stretch its TextMeshPro twin (a child that already fills it)
            _libInfo.Item.rectTransform.sizeDelta = new Vector2(380f, top - bottom);
            _libInfo.Pos(_lr - 200f, (top + bottom) / 2f);
            _libInfo.Set(text);
            ForgeLook.Fit(_libInfo, 14);
        }

        /// <summary>The author's fields shown for the player's own art, filled with its name and description.</summary>
        private static void ShowArtEdit()
        {
            var art = SelectedArt;
            var on = LibraryMine && art != null;
            foreach (var item in new UIItemBase[] { _libNameLabel, _libName, _libDescLabel, _libDesc, _libSave, _libHide, _libDelete, _libDesign }) item.Active(on);
            // one's own art is not liked: "Update design" in the place of "Like"
            _libLike.Active(!on);
            if (!on) return;
            _libName.Set(art.Name ?? string.Empty);
            _libDesc.Set(art.Description ?? string.Empty);
        }

        // ------------------------------------------------------------------ actions

        /// <summary>"Learn": the selected art made a draft (its code asked: counted as a copy), forged as any draft. True: asked.</summary>
        public static bool ClickLearnArt()
        {
            var art = SelectedArt;
            if (art == null) return false;
            return Download(art.Id);
        }

        /// <summary>"Like" / "Unlike" of the selected art (not the player's own). True: asked.</summary>
        public static bool ClickLikeArt()
        {
            var art = SelectedArt;
            if (art == null || LibraryMine) return false;
            var id = art.Id;
            var on = !LibraryLiked;
            var path = ArtLibrary.LikePath(id);
            return LibraryCall("like", account => on ? account.PostJson(path, "{}", ArtUpload.WEBSITE_CLIENT) : account.DeleteJson(path, ArtUpload.WEBSITE_CLIENT), a =>
            {
                if (!a.Ok) { TellLibrary(GameTool.LS(ArtLibrary.TextKey(a.Result))); return; }
                var now = SelectedArt;
                if (now == null || now.Id != id) return;
                LibraryLiked = on;
                if (a.Likes >= 0) now.Likes = a.Likes;
                ShowLibraryRows();
                ShowArtInfo(now, ForgeDraft.FromCode(now.Code));
            });
        }

        /// <summary>"Save": the name and description of the player's own selected art (<paramref name="name"/>,
        /// <paramref name="desc"/>: those instead, tests). True: asked.</summary>
        public static bool ClickSaveArt(string name = null, string desc = null)
        {
            var art = SelectedArt;
            if (art == null || !LibraryMine) return false;
            if (name != null) _libName.Set(name);
            if (desc != null) _libDesc.Set(desc);
            var n = (_libName.Get()?.ToString() ?? string.Empty).Trim();
            var dsc = (_libDesc.Get()?.ToString() ?? string.Empty).Trim();
            if (n.Length == 0) { TellLibrary(GameTool.LS("doc_lib_err_no_name")); return false; }
            return ChangeArt(ArtLibrary.ChangeBody(n, dsc, null), now =>
            {
                now.Name = n.Length > ArtUpload.MAX_NAME ? n.Substring(0, ArtUpload.MAX_NAME).Trim() : n;
                now.Description = dsc.Length == 0 ? null : dsc;
                TellLibrary(LocalTextHelper.LSF("doc_lib_saved", now.Name));
            });
        }

        /// <summary>"Hide" / "Show" of the player's own selected art. True: asked.</summary>
        public static bool ClickHideArt()
        {
            var art = SelectedArt;
            if (art == null || !LibraryMine) return false;
            var hide = !art.Hidden;
            return ChangeArt(ArtLibrary.ChangeBody(null, null, hide), now =>
            {
                now.Hidden = hide;
                UITipItem.AddTip(LocalTextHelper.LSF(hide ? "doc_lib_hidden_now" : "doc_lib_shown_now", now.Name));
            });
        }

        private static bool ChangeArt(string body, Action<ArtItem> changed)
        {
            var id = SelectedArt.Id;
            return LibraryCall("change", account => account.PatchJson(ArtLibrary.ArtPath(id), body, ArtUpload.WEBSITE_CLIENT), a =>
            {
                if (!a.Ok) { TellLibrary(GameTool.LS(ArtLibrary.TextKey(a.Result))); return; }
                var now = LibraryArts.FirstOrDefault(x => x.Id == id);
                if (now == null) return;
                changed(now);
                ShowLibraryRows();
                if (SelectedArt == now)
                {
                    ShowArtInfo(now, ForgeDraft.FromCode(now.Code));
                    ShowArtEdit();
                }
            });
        }

        /// <summary>"Delete" of the player's own selected art, once the player confirmed (<paramref name="ask"/>
        /// false: no question, tests). True: asked or deleted.</summary>
        public static bool ClickDeleteArt(bool ask = true)
        {
            var art = SelectedArt;
            if (art == null || !LibraryMine) return false;
            if (ask)
            {
                g.ui.MsgBox(GameTool.LS("doc_web_title"), LocalTextHelper.LSF("doc_lib_delete_ask", art.Name), MsgBoxButtonEnum.YesNo, () => DeleteArt(art.Id, art.Name));
                return true;
            }
            return DeleteArt(art.Id, art.Name);
        }

        private static bool DeleteArt(long id, string name)
        {
            return LibraryCall("delete", account => account.DeleteJson(ArtLibrary.ArtPath(id), ArtUpload.WEBSITE_CLIENT), a =>
            {
                if (!a.Ok) { TellLibrary(GameTool.LS(ArtLibrary.TextKey(a.Result))); return; }
                UITipItem.AddTip(LocalTextHelper.LSF("doc_lib_deleted", name));
                // the page again (the art gone); a page left empty: the one before
                var page = LibraryArts.Count <= 1 && LibraryFilter.Page > 1 ? LibraryFilter.Page - 1 : LibraryFilter.Page;
                _libFacetsWanted = true;
                LoadLibrary(page);
            });
        }

        /// <summary>
        /// "Update design" of the player's own selected art: <paramref name="draft"/> (null: LibraryDraft, the draft selected
        /// in Dao Insight) becomes its design, once the player confirmed (<paramref name="ask"/> false: no question, tests);
        /// its name, description, likes and copies stay. True: asked or sent.
        /// </summary>
        public static bool ClickDesignArt(ForgeDraft draft = null, bool ask = true)
        {
            var art = SelectedArt;
            var d = draft ?? LibraryDraft;
            if (art == null || !LibraryMine) return false;
            if (d == null) { TellLibrary(GameTool.LS("doc_lib_design_no_draft")); return false; }
            var copy = d.Clone();
            if (ask)
            {
                g.ui.MsgBox(GameTool.LS("doc_web_title"), LocalTextHelper.LSF("doc_lib_design_ask", art.Name, copy.Name ?? "-"), MsgBoxButtonEnum.YesNo, () => SendDesign(art.Id, copy));
                return true;
            }
            return SendDesign(art.Id, copy);
        }

        private static bool SendDesign(long id, ForgeDraft d)
        {
            var body = ArtLibrary.DesignBody(d);
            return LibraryCall("design", account => account.PatchJson(ArtLibrary.ArtPath(id), body, ArtUpload.WEBSITE_CLIENT), a =>
            {
                var i = LibraryArts.FindIndex(x => x.Id == id);
                var name = i >= 0 ? LibraryArts[i].Name : d.Name;
                if (!a.Ok)
                {
                    // {0} the art, {1} the page of the art that has the design (duplicate, taken; empty: a hidden one), {3} the rules broken
                    var page = ArtUpload.ArtPage(FouruWebsite.Account.BaseUrl(), a.Id) ?? string.Empty;
                    TellLibrary(LocalTextHelper.LSF(ArtLibrary.TextKey(a.Result), name ?? string.Empty, page, 0, string.Join(", ", a.Errors)));
                    return;
                }
                _libFacetsWanted = true;
                if (i < 0) return;
                LibraryArts[i] = a.Art;
                UITipItem.AddTip(LocalTextHelper.LSF("doc_lib_design_saved", a.Art.Name));
                if (LibrarySelected != i) { ShowLibraryRows(); return; }
                LibraryLiked = a.Liked;
                LibraryMine = a.Mine;
                var e = EffectCatalogHelper.Find(a.Art.EffectPath);
                if (e != null) Preview?.Show(e);
                else Preview?.Clear();
                ShowLibraryRows();
                ShowArtInfo(a.Art, ForgeDraft.FromCode(a.Art.Code));
                ShowArtEdit();
            }, ArtLibraryAnswer.ReadDesign);
        }

        // ------------------------------------------------------------------ calls

        /// <summary>
        /// A call of the window on a thread (one at a time), its answer applied on the main thread (OnMonoUpdate). False:
        /// not called (a call waits, the player's sync off).
        /// </summary>
        private static bool LibraryCall(string what, Func<WebAccount, WebAccount.Reply> send, Action<ArtLibraryAnswer> done, Func<int, string, ArtLibraryAnswer> read = null)
        {
            read = read ?? ArtLibraryAnswer.Read;
            if (_libBusy || !CallsOn()) return false;
            var account = FouruWebsite.Account;
            _libBusy = true;
            DebugHelper.WriteLine($"DaoOfCreation-Website: library {what}");
            Task.Run(() =>
            {
                ArtLibraryAnswer a;
                try
                {
                    var reply = send(account);
                    a = read(reply?.Status ?? 0, reply?.Body);
                }
                catch (Exception ex)
                {
                    DebugHelper.WriteLine(ex);
                    a = read(0, null);
                }
                _libArrived.Enqueue(() =>
                {
                    _libBusy = false;
                    if (what != "facets") LastLibraryAnswer = a;
                    DebugHelper.WriteLine($"DaoOfCreation-Website: library {what} answer {a.Result} (HTTP {a.Status}{(a.Error == null ? "" : ", " + a.Error)})");
                    if (LibraryWindow == null) return;
                    done(a);
                    RunQueuedLibrary();
                });
            });
            return true;
        }

        /// <summary>The page of the selected art asked while a call waited (SelectArt).</summary>
        private static bool _libQueuedView;

        /// <summary>What the player asked while a call waited: the last page asked first (it selects its first art), else the
        /// page of the art selected meanwhile.</summary>
        private static void RunQueuedLibrary()
        {
            if (_libBusy) return;
            if (_libQueuedPage > 0)
            {
                var page = _libQueuedPage;
                _libQueuedPage = 0;
                _libQueuedView = false;
                LoadLibrary(page);
                return;
            }
            if (_libQueuedView)
            {
                _libQueuedView = false;
                if (SelectedArt != null && !SelectedArt.Detailed)
                {
                    SelectArt(LibrarySelected);
                    if (_libBusy) return;
                }
            }
            if (_libFacetsWanted) LoadFacets();
        }

        /// <summary>The numbers of arts of each filter value were asked for the search (by a new search, a deletion, a new design).</summary>
        private static bool _libFacetsWanted;

        /// <summary>Asks the numbers of arts of each filter value for the search shown; a failed answer: the names only.</summary>
        private static void LoadFacets()
        {
            _libFacetsWanted = false;
            if (LibraryWindow == null) return;
            var path = ArtLibrary.FacetsPath(LibraryFilter);
            LibraryCall("facets", account => account.GetJson(path, ArtUpload.WEBSITE_CLIENT), a =>
            {
                // a search changed meanwhile asks its own numbers
                if (ArtLibrary.FacetsPath(LibraryFilter) != path) return;
                ShowFacets(a.Ok ? a.Facets : null);
            });
        }

        //every frame, from CheckLibraryAnswers: the answers of the window's calls
        private static void CheckBrowseAnswers()
        {
            while (_libArrived.TryDequeue(out var apply))
            {
                try { apply(); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }
    }
}
