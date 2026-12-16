// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.Tests
{
    public class XamlStyleTest
    {
        private static readonly XamlProperty<string> TooltipProperty = new XamlProperty<string>(
            nameof(Control.TooltipText), target => ((Control)target).TooltipText, (target, value) => ((Control)target).TooltipText = value);

        [Test]
        public void Resources_UseLexicalLookupAndDynamicRestoration()
        {
            using var context = new UIContext();
            context.Resources["accent"] = "context";
            var root = new Control();
            root.Resources["accent"] = "root";
            var child = new Control { TooltipText = "base" };
            root.AddChild(child);
            DynamicResource.Attach(root, child, TooltipProperty, "accent");
            context.Add(root);

            Assert.That(StaticResource.Resolve<string>(child, "accent"), Is.EqualTo("root"));
            Assert.That(child.TooltipText, Is.EqualTo("root"));
            root.Resources["accent"] = "changed";
            Assert.That(child.TooltipText, Is.EqualTo("changed"));
            root.Resources.Remove("accent");
            Assert.That(child.TooltipText, Is.EqualTo("context"));
            context.Remove(root);
            Assert.That(child.TooltipText, Is.EqualTo("base"));
        }

        [Test]
        public void Resources_FollowLogicalOwnerThroughVisualProjection()
        {
            using var context = new UIContext();
            var root = new Control();
            var owner = new Control();
            var host = new Control();
            var child = new Control { TooltipText = "base" };
            owner.Resources["accent"] = "owner";
            owner.AddChild(child);
            root.AddChild(owner);
            root.AddChild(host);
            DynamicResource.Attach(root, child, TooltipProperty, "accent");
            context.Add(root);

            host.ProjectVisualChild(child);
            Assert.That(child.TooltipText, Is.EqualTo("owner"));
            owner.Resources["accent"] = "changed";
            Assert.That(child.TooltipText, Is.EqualTo("changed"));
        }

        [Test]
        public void Resources_KeepRemainingBindingsLiveAfterOneIsDisposedAndTheTargetMoves()
        {
            var secondValue = new XamlProperty<string>(nameof(Control.Name), target => ((Control)target).Name,
                (target, value) => ((Control)target).Name = value);
            using var context = new UIContext();
            var root = new Control();
            var firstParent = new Control();
            var secondParent = new Control();
            var target = new Control { TooltipText = "base" };
            root.AddChild(firstParent);
            root.AddChild(secondParent);
            firstParent.AddChild(target);
            firstParent.Resources["text"] = "first";
            firstParent.Resources["name"] = "first-name";
            secondParent.Resources["name"] = "second-name";

            using var text = DynamicResource.Attach(root, target, TooltipProperty, "text");
            using var name = DynamicResource.Attach(root, target, secondValue, "name");
            context.Add(root);
            Assert.That(target.TooltipText, Is.EqualTo("first"));
            Assert.That(target.Name, Is.EqualTo("first-name"));

            text.Dispose();
            firstParent.RemoveChild(target);
            secondParent.AddChild(target);
            Assert.That(target.TooltipText, Is.EqualTo("base"));
            Assert.That(target.Name, Is.EqualTo("second-name"));
            firstParent.Resources["name"] = "old-owner";
            secondParent.Resources["name"] = "new-owner";
            Assert.That(target.Name, Is.EqualTo("new-owner"));
        }

        [Test]
        public void Resources_RespectSeparateStyleScopesOnTheSameTarget()
        {
            var target = new Control();
            var firstScope = new Control();
            var secondScope = new Control();
            firstScope.Resources["value"] = "first";
            secondScope.Resources["value"] = "second";
            var nameProperty = new XamlProperty<string>(nameof(Control.Name), control => ((Control)control).Name,
                (control, value) => ((Control)control).Name = value);
            using var first = new DynamicResourceExpression<string>(target, TooltipProperty, "value", null,
                XamlValueLayer.Style, 0, firstScope);
            using var second = new DynamicResourceExpression<string>(target, nameProperty, "value", null,
                XamlValueLayer.Style, 0, secondScope);

            firstScope.Resources["value"] = "updated";
            Assert.That(target.TooltipText, Is.EqualTo("updated"));
            Assert.That(target.Name, Is.EqualTo("second"));
            target.Resources["value"] = "local";
            Assert.That(target.TooltipText, Is.EqualTo("local"));
            Assert.That(target.Name, Is.EqualTo("local"));
        }

        [Test]
        public void Resources_DoNotReviveABindingDisposedDuringAnotherResourceUpdate()
        {
            var target = new Control { Name = "initial" };
            target.Resources["text"] = "first";
            target.Resources["name"] = "linked";
            IDisposable second = null;
            var cancellingProperty = new XamlProperty<string>(nameof(Control.TooltipText), control => ((Control)control).TooltipText,
                (control, value) =>
                {
                    ((Control)control).TooltipText = value;
                    if (value == "cancel") second?.Dispose();
                });
            var nameProperty = new XamlProperty<string>(nameof(Control.Name), control => ((Control)control).Name,
                (control, value) => ((Control)control).Name = value);
            using var first = new DynamicResourceExpression<string>(target, cancellingProperty, "text", null, XamlValueLayer.Local, 0);
            using var secondBinding = new DynamicResourceExpression<string>(target, nameProperty, "name", null, XamlValueLayer.Local, 0);
            second = secondBinding;
            Assert.That(target.Name, Is.EqualTo("linked"));

            target.Resources["text"] = "cancel";
            Assert.That(target.Name, Is.EqualTo("initial"));
        }

        [Test]
        public void Resources_AttachManySettersAcrossDeepControlSubtrees()
        {
            static long Attach(int targetCount)
            {
                using var context = new UIContext();
                var root = new Control();
                root.Resources["text"] = "value";
                var parent = root;
                for (var level = 0; level < 12; level++)
                {
                    var child = new Control();
                    parent.AddChild(child);
                    parent = child;
                }

                var targets = new Control[targetCount];
                for (var index = 0; index < targetCount; index++)
                {
                    targets[index] = new Control();
                    parent.AddChild(targets[index]);
                }
                var setter = new DynamicStyleSetter<string>(TooltipProperty, "text");
                var handles = new IDisposable[targetCount * 8];

                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var index = 0; index < handles.Length; index++)
                    handles[index] = setter.Apply(targets[index / 8], index);
                context.Add(root);
                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

                Assert.That(targets[0].TooltipText, Is.EqualTo("value"));
                foreach (var handle in handles) handle.Dispose();
                return allocated;
            }

            Attach(2);
            var allocated = Attach(128);
            TestContext.Out.WriteLine($"1,024 dynamic setters allocated {allocated} bytes during attachment.");
            // Rebuilding and removing thousands of separate resource handlers used to allocate over 110 MiB.
            Assert.That(allocated, Is.LessThan(4 * 1024 * 1024));
        }

        [Test]
        public void StyleEngine_CodeBuiltControl_ReceivesClassStyleAndStatePseudoRules()
        {
            var root = new Control();
            StyleEngine.Attach(root, new[] { CreateStyle("Button.primary", "styled"), CreateStyle("Button.primary:hover", "hovered") });

            var button = new Button();
            button.Classes.Add("primary");
            root.AddChild(button);

            Assert.That(button.TooltipText, Is.EqualTo("styled"));
            Assert.That(StyleInspector.Inspect(button).Rules.Single(rule => rule.Selector == "Button.primary:hover").Reason, Does.Contain(":hover"));
        }

        private static DataTemplate Isolated(DataTemplateFactory<string> factory)
        {
            var template = DataTemplate.Create(factory);
            template.IsolateStyles = true;
            return template;
        }

        private static (Control Root, ItemsControl Items) ItemsUnderStyledRoot(bool isolate)
        {
            var root = new Control { Size = new Vector2(300, 200) };
            var template = DataTemplate.Create<string>((context, item) =>
            {
                var row = new Control();
                var label = new Control();
                label.Classes.Add("row-label");
                row.AddChild(label);
                return row;
            });
            template.IsolateStyles = isolate;
            var items = new ItemsControl { Size = new Vector2(300, 200), ItemTemplate = template, ItemsSource = new[] { "a" } };
            root.AddChild(items);
            var context = new UIContext { ViewportSize = new Vector2(300, 200) };
            context.Add(root);
            StyleEngine.Attach(root, new[] { CreateStyle("Control.row-label", "styled") });
            context.Layout();
            return (root, items);
        }

        [Test]
        public void Styles_AttachedAboveAnItemsControl_ReachItsDataTemplateRowsWithoutAnOptIn()
        {
            var (_, items) = ItemsUnderStyledRoot(isolate: false);

            Assert.That(FindClass(items.GetRealizedContainer(0), "row-label").TooltipText, Is.EqualTo("styled"));
        }

        [Test]
        public void DataTemplate_IsolateStyles_KeepsTheRowAsItsOwnStyleBoundary()
        {
            var (_, items) = ItemsUnderStyledRoot(isolate: true);

            Assert.That(FindClass(items.GetRealizedContainer(0), "row-label").TooltipText, Is.Not.EqualTo("styled"));
        }

        [Test]
        public void ListRow_Content_MatchesTheSelectedAndHoverStateOfItsContainer()
        {
            var root = new Control { Size = new Vector2(300, 200) };
            var template = DataTemplate.Create<string>((context, item) =>
            {
                var row = new Control();
                row.Classes.Add("row-view");
                return row;
            });
            var list = new ListBox { Size = new Vector2(300, 200), ItemTemplate = template, ItemsSource = new[] { "a", "b" } };
            root.AddChild(list);
            var context = new UIContext { ViewportSize = new Vector2(300, 200) };
            context.Add(root);
            StyleEngine.Attach(root, new[] { CreateStyle("Control.row-view", "rest"), CreateStyle("Control.row-view:selected", "selected") });
            context.Layout();
            var row = FindClass(list.GetRealizedContainer(0), "row-view");
            Assert.That(row.TooltipText, Is.EqualTo("rest"));

            list.SelectedIndex = 0;
            context.Layout();

            Assert.That(row.TooltipText, Is.EqualTo("selected"));
            Assert.That(FindClass(list.GetRealizedContainer(1), "row-view").TooltipText, Is.EqualTo("rest"));
        }

        [Test]
        public void StyleQuery_FindsControlsByTypeClassDataAndStructure_LikeQuerySelectorAll()
        {
            var root = new Control();
            var a = new Control(); var b = new Control(); var c = new Control();
            a.Classes.Add("item"); b.Classes.Add("item"); c.Classes.Add("other");
            root.AddChild(a); root.AddChild(b); root.AddChild(c);
            b.SetData("state", "open");

            Assert.That(StyleQuery.Select(root, ".item"), Is.EqualTo(new[] { a, b }));
            Assert.That(StyleQuery.Select(root, ".item[data-state=open]"), Is.EqualTo(new[] { b }));
            Assert.That(StyleQuery.Select(root, "Control:last-child"), Is.EqualTo(new[] { c }));
            Assert.That(StyleQuery.Select(root, "Control:nth-child(2)"), Is.EqualTo(new[] { b }));
            Assert.That(StyleQuery.Select(root, ".missing"), Is.Empty);
        }

        [Test]
        public void TheInspector_ListsDynamicResourceSetters_WithTheirPropertyAndCurrentValue()
        {
            var root = new Control();
            var target = new Control();
            target.Classes.Add("tinted");
            root.AddChild(target);
            root.Resources["tip"] = "from a token";
            var style = new Style("Control.tinted");
            style.Setters.Add(new DynamicStyleSetter<string>(TooltipProperty, "tip"));
            StyleEngine.Attach(root, new[] { style });

            var inspection = StyleInspector.Inspect(target);

            Assert.That(target.TooltipText, Is.EqualTo("from a token"));
            Assert.That(inspection.Rules.Single(rule => rule.Matched).Properties, Is.EqualTo(new[] { TooltipProperty.Name }));
            Assert.That(inspection.Winners.Single(winner => winner.Property == TooltipProperty.Name).Value, Is.EqualTo("from a token"));
        }

        [Test]
        public void DataAttributeSelectors_MatchAndReEvaluateWhenTheDataChanges()
        {
            var root = new Control();
            var target = new Control();
            root.AddChild(target);
            StyleEngine.Attach(root, new[] { CreateStyle("Control[data-state=open]", "open"), CreateStyle("Control[data-flag]", "flag") });

            Assert.That(target.TooltipText, Is.Not.EqualTo("open"));
            target.SetData("state", "open");
            var dbg = StyleInspector.Inspect(target);
            Assert.That(target.TooltipText, Is.EqualTo("open"), string.Join("|", dbg.Rules.Select(r => r.Selector + ":" + r.Matched + ":" + r.Reason)));
            target.SetData("state", "closed");
            Assert.That(target.TooltipText, Is.Not.EqualTo("open"));
            target.DataSet = "flag=1";
            Assert.That(target.TooltipText, Is.EqualTo("flag"));
            Assert.That(StyleInspector.Inspect(target).Rules.Single(r => r.Selector.Contains("data-state")).Reason, Does.Contain("state"));
        }

        [Test]
        public void StructuralSelectors_FirstLastNthAndEmpty_FollowTheChildList()
        {
            var root = new Control();
            var a = new Control(); var b = new Control(); var c = new Control();
            root.AddChild(a); root.AddChild(b); root.AddChild(c);
            StyleEngine.Attach(root, new[]
            {
                CreateStyle("Control:first-child", "first"),
                CreateStyle("Control:last-child", "last"),
                CreateStyle("Control:nth-child(2n)", "even"),
                CreateStyle("Control:nth-child(odd)", "odd"),
                CreateStyle("Control:empty", "empty"),
            });

            Assert.That(a.TooltipText, Is.EqualTo("empty"));
            Assert.That(StyleInspector.Inspect(a).Winners.Single(w => w.Property == "TooltipText").Source, Does.Contain(":empty"));
            Assert.That(StyleInspector.Inspect(a).Rules.Count(r => r.Matched), Is.EqualTo(3)); // first, odd and empty match a
            Assert.That(StyleInspector.Inspect(b).Rules.Single(r => r.Selector.Contains("2n")).Matched, Is.True);
            Assert.That(StyleInspector.Inspect(c).Rules.Single(r => r.Selector.Contains("last-child")).Matched, Is.True);

            root.RemoveChild(a);

            Assert.That(StyleInspector.Inspect(b).Rules.Single(r => r.Selector.Contains("first-child")).Matched, Is.True);
            Assert.That(StyleInspector.Inspect(c).Rules.Single(r => r.Selector.Contains("2n")).Matched, Is.True);
        }

        [Test]
        public void StyleEngine_AttachFrom_GivesATemplateScopedViewTheStylesOfASource()
        {
            var source = new Control();
            var merged = new ResourceDictionary();
            merged.Add("Row", CreateStyle("Control.row-label", "styled"));
            source.Resources.MergedDictionaries.Add(merged);
            source.Resources.Add("NotAStyle", 42);

            var root = new Control { Size = new Vector2(300, 200) };
            var items = new ItemsControl
            {
                Size = new Vector2(300, 200),
                ItemTemplate = Isolated((context, item) =>
                {
                    var row = new Control();
                    var label = new Control();
                    label.Classes.Add("row-label");
                    row.AddChild(label);
                    StyleEngine.AttachFrom(row, source);
                    return row;
                }),
                ItemsSource = new[] { "a" },
            };
            root.AddChild(items);
            using var context = new UIContext { ViewportSize = new Vector2(300, 200) };
            context.Add(root);
            StyleEngine.Attach(root, new[] { CreateStyle("Control.row-label", "root") });
            context.Layout();

            var label2 = FindClass(items.GetRealizedContainer(0), "row-label");

            Assert.That(label2.TooltipText, Is.EqualTo("styled"));
            Assert.That(FindClass(items.GetRealizedContainer(0), "row-label").TryFindResource("NotAStyle", out var shared), Is.True);
            Assert.That(shared, Is.EqualTo(42));
        }

        private static Control FindClass(Control control, string className)
        {
            if (control.Classes.Contains(className)) return control;
            foreach (var child in control.VisualChildren)
                if (FindClass(child, className) is { } found) return found;
            return null;
        }

        [Test]
        public void StyleInspector_ExplainsMatchedWinningAndUnmatchedRules()
        {
            var root = new Control();
            var target = new Control();
            target.Classes.Add("card");
            root.AddChild(target);
            StyleEngine.Attach(root, new[]
            {
                CreateStyle("Control.card", "base"),
                CreateStyle("Control.card:hover", "hovered"),
                CreateStyle("Control.missing", "never"),
            });

            var inspection = StyleInspector.Inspect(target);

            Assert.Multiple(() =>
            {
                Assert.That(inspection.Classes, Is.EqualTo(new[] { "card" }));
                Assert.That(inspection.Rules.Count(rule => rule.Matched), Is.EqualTo(1));
                var winner = inspection.Winners.Single(w => w.Property == "TooltipText");
                Assert.That(winner.Value, Is.EqualTo("base"));
                Assert.That(winner.Source, Is.EqualTo("Control.card"));
                Assert.That(inspection.Rules.Single(r => r.Selector == "Control.card:hover").Reason, Does.Contain(":hover"));
                Assert.That(inspection.Rules.Single(r => r.Selector == "Control.missing").Reason, Does.Contain("'missing'"));
            });
        }

        [Test]
        public void StyleInspector_ReportsMissingScopeForUnattachedStyleBoundary()
        {
            var inspection = StyleInspector.Inspect(new Control());

            Assert.That(inspection.Rules.Single().Reason, Does.Contain("AttachFrom"));
        }

        [Test]
        public void Styles_ResolveSpecificityOrderAndLocalPrecedence()
        {
            var button = new Button { Name = "Action", TooltipText = "base" };
            button.Classes.Add("primary");
            var typeStyle = CreateStyle("Button", "type");
            var classStyle = CreateStyle("Button.primary", "class");
            var nameStyle = CreateStyle("#Action", "name");
            StyleEngine.Attach(button, new[] { typeStyle, classStyle, nameStyle });
            Assert.That(button.TooltipText, Is.EqualTo("name"));

            using var local = XamlValues.Set(button, TooltipProperty, XamlValueLayer.Local, "local");
            button.Name = "Other";
            Assert.That(button.TooltipText, Is.EqualTo("local"));
            local.Dispose();
            Assert.That(button.TooltipText, Is.EqualTo("class"));
            button.Classes.Remove("primary");
            Assert.That(button.TooltipText, Is.EqualTo("type"));
        }

        [Test]
        public void Styles_UseStableRegistrationAndDeclarationOrderForEqualSpecificity()
        {
            var outer = new Control();
            var inner = new Control();
            var button = new Button { TooltipText = "base" };
            button.Classes.Add("shared");
            button.Classes.Add("first");
            button.Classes.Add("second");
            outer.AddChild(inner);
            inner.AddChild(button);

            using var early = StyleEngine.Attach(outer, new[]
            {
                CreateStyle("Button.shared", "earlier rule"),
                CreateStyle("Button.first", "later rule in first sheet"),
            });
            Assert.That(button.TooltipText, Is.EqualTo("later rule in first sheet"));

            using var late = StyleEngine.Attach(inner, new[] { CreateStyle("Button.second", "later sheet") });
            Assert.That(button.TooltipText, Is.EqualTo("later sheet"));
            button.Classes.Remove("first");
            button.Classes.Add("first");
            Assert.That(button.TooltipText, Is.EqualTo("later sheet"));
            button.Classes.Remove("second");
            Assert.That(button.TooltipText, Is.EqualTo("later rule in first sheet"));
            button.Classes.Add("second");
            Assert.That(button.TooltipText, Is.EqualTo("later sheet"));

            var scope = ViewAttachment.PromoteTemplateScope(outer);
            scope.Activate();
            Assert.That(button.TooltipText, Is.EqualTo("later sheet"));
            Assert.That(StyleInspector.Inspect(button).Winners.Single(winner => winner.Property == "TooltipText").Source,
                Is.EqualTo("Button.second"));
            late.Dispose();
            Assert.That(button.TooltipText, Is.EqualTo("later rule in first sheet"));
        }

        [Test]
        public void Styles_TrackPseudoStatesAndNewChildren()
        {
            using var context = new UIContext { ViewportSize = new Vector2(200, 100) };
            var root = new Control { Size = new Vector2(200, 100) };
            var hoverStyle = CreateStyle("Button:hover", "hover");
            var disabledStyle = CreateStyle("Button:disabled", "disabled");
            StyleEngine.Attach(root, new[] { hoverStyle, disabledStyle });
            context.Add(root);
            var button = new Button { Position = new Vector2(10, 10), Size = new Vector2(80, 30), TooltipText = "base" };
            root.AddChild(button);

            context.Update(new GameTime(), new MouseState(20, 20, 0, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released), new KeyboardState());
            Assert.That(button.TooltipText, Is.EqualTo("hover"));
            button.Enabled = false;
            Assert.That(button.TooltipText, Is.EqualTo("disabled"));
            root.RemoveChild(button);
            Assert.That(button.TooltipText, Is.EqualTo("base"));
        }

        [Test]
        public void Styles_TrackTemplateVisualChildren()
        {
            var control = new TemplateStyleProbe();
            StyleEngine.Attach(control, new[] { CreateStyle("TemplateStyleProbe >> Button", "template") });
            var part = new Button { TooltipText = "base" };

            control.Template = new ControlTemplate(typeof(TemplateStyleProbe), _ => part);
            Assert.That(part.TooltipText, Is.EqualTo("template"));

            control.Template = null;
            Assert.That(part.TooltipText, Is.EqualTo("base"));
        }

        [Test]
        public void Selectors_DoNotCrossTemplateBoundariesWithoutTemplateCombinator()
        {
            var control = new TemplateStyleProbe();
            using var attachment = StyleEngine.Attach(control, new[] { CreateStyle("Button", "unexpected") });
            var part = new Button { TooltipText = "base" };

            control.Template = new ControlTemplate(typeof(TemplateStyleProbe), _ => part);

            Assert.That(part.TooltipText, Is.EqualTo("base"));
        }

        [Test]
        public void Selectors_RejectMalformedCombinators()
        {
            Assert.Throws<FormatException>(() => StyleSelector.Parse("Panel > > Button"));
        }

        [Test]
        public void Selectors_InvalidateDescendantsWhenAncestorTermsChange()
        {
            var root = new Control();
            var wrapper = new Control();
            var button = new Button { TooltipText = "base" };
            root.AddChild(wrapper);
            wrapper.AddChild(button);
            using var attachment = StyleEngine.Attach(root, new[] { CreateStyle("Control.scope Button", "matched") });

            Assert.That(button.TooltipText, Is.EqualTo("base"));
            root.Classes.Add("scope");
            Assert.That(button.TooltipText, Is.EqualTo("matched"));
            root.Classes.Remove("scope");
            Assert.That(button.TooltipText, Is.EqualTo("base"));
        }

        [Test]
        public void Selectors_FilterUnrelatedAncestorDependencies()
        {
            var root = new Control();
            var button = new Button { TooltipText = "base" };
            var probe = new CountingSelectorProbe();
            root.AddChild(button);
            root.AddChild(probe);
            using var attachment = StyleEngine.Attach(root, new[]
            {
                CreateStyle("Control.scope Button", "matched"),
                CreateStyle("Control.other CountingSelectorProbe:watched", "unrelated"),
            });
            probe.PseudoStateQueryCount = 0;

            root.Classes.Add("scope");

            Assert.Multiple(() =>
            {
                Assert.That(button.TooltipText, Is.EqualTo("matched"));
                Assert.That(probe.PseudoStateQueryCount, Is.Zero);
            });
        }

        [Test]
        public void LargeStyleTree_SharesSubscriptionHandlersAcrossControls()
        {
            const int childCount = 256;
            var root = new Control();
            for (var index = 0; index < childCount; index++)
                root.AddChild(new Control());

            var styles = new[] { new Style("Button.unused") };
            using (StyleEngine.Attach(root, styles)) { }

            var before = GC.GetAllocatedBytesForCurrentThread();
            using var attachment = StyleEngine.Attach(root, styles);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        TestContext.Out.WriteLine($"Style attachment across {childCount} children allocated {allocated} bytes.");

            // Include registrations, event subscriptions and the attachment dictionary.
            // Per-control cleanup delegates and their backing lists blow through this budget.
            Assert.That(allocated, Is.LessThan(126 * 1024));
        }

        [Test]
        public void SelectorCandidateAndMatchingTraversalsAvoidPerMatchAllocations()
        {
            const int iterations = 10_000;
            var root = new Control();
            root.Classes.Add("scope");
            var button = new Button();
            button.Classes.Add("primary");
            root.AddChild(button);

            var selector = StyleSelector.Parse("Border.missing, Control.scope > Button.primary");
            var single = StyleSelector.Parse("Button.primary");
            _ = Evaluate(256);
            var before = GC.GetAllocatedBytesForCurrentThread();
            var matches = Evaluate(iterations);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            TestContext.Out.WriteLine($"{iterations} selector rounds allocated {allocated} bytes.");
            Assert.That(matches, Is.EqualTo(iterations * 3));
            // Allow runtime bookkeeping while catching per-match allocations over 10,000 rounds.
            Assert.That(allocated, Is.LessThan(64 * 1024));

            int Evaluate(int count)
            {
                var matched = 0;
                for (var index = 0; index < count; index++)
                {
                    if (selector.HasAncestorDependencies && !single.HasAncestorDependencies) matched++;
                    if (selector.CouldDependOnAncestor(root) && !selector.CouldDependOnAncestor(button)) matched++;
                    if (selector.TryMatch(button, root, out var specificity) && specificity > 0) matched++;
                }
                return matched;
            }
        }

        [Test]
        public void Selectors_CrossOneControlTemplateBoundaryPerTemplateCombinator()
        {
            var outer = new OuterTemplateProbe();
            var inner = new InnerTemplateProbe();
            var part = new Border { TooltipText = "base" };
            using var attachment = StyleEngine.Attach(outer, new[]
            {
                CreateStyle("OuterTemplateProbe >> InnerTemplateProbe >> Border", "nested"),
            });

            outer.Template = new ControlTemplate(typeof(OuterTemplateProbe), _ => inner);
            inner.Template = new ControlTemplate(typeof(InnerTemplateProbe), _ => part);

            Assert.That(part.TooltipText, Is.EqualTo("nested"));
        }

        [Test]
        public void SelectorListsUseTheMostSpecificMatchingArm()
        {
            var button = new Button { Name = "Action", TooltipText = "base" };
            button.Classes.Add("primary");
            var listStyle = CreateStyle("Button, #Action", "list");
            var classStyle = CreateStyle("Button.primary", "class");
            using var attachment = StyleEngine.Attach(button, new[] { listStyle, classStyle });

            Assert.That(button.TooltipText, Is.EqualTo("list"));
            button.Name = "Other";
            Assert.That(button.TooltipText, Is.EqualTo("class"));
        }

        [Test]
        public void TypeFilteredStylesKeepBaseTypesSelectorListsAndDeclarationOrder()
        {
            var root = new Control();
            var button = new Button();
            var label = new Label();
            label.Classes.Add("primary");
            root.AddChild(button);
            root.AddChild(label);
            var qualifiedSelector = new StyleSelector(new[]
            {
                new StyleSelectorArm(new[]
                {
                    new StyleSelectorCompound(typeof(Label).FullName, false, null, Array.Empty<string>(),
                        Array.Empty<string>(), Array.Empty<StyleSelectorCompound>()),
                }, Array.Empty<StyleSelectorCombinator>()),
            });
            var qualifiedStyle = new Style(qualifiedSelector);
            qualifiedStyle.AddSetter(new StyleSetter<string>(TooltipProperty, "qualified label"));
            using var attachment = new StyleAttachment(root, new[]
            {
                CreateStyle("Label", "label"),
                CreateStyle("Button, .primary", "selector list"),
                CreateStyle("BaseButton", "base button"),
                CreateStyle("Control.scope > Button", "scoped button"),
                CreateStyle("Control", "last base control"),
                qualifiedStyle,
            }, firstRuleOrder: 0);

            Assert.That(attachment.GetStylesForSubjectType(typeof(Button)), Is.EqualTo(new[] { 1, 2, 3, 4 }));
            Assert.That(attachment.GetStylesForSubjectType(typeof(Label)), Is.EqualTo(new[] { 0, 1, 4, 5 }));
            Assert.That(button.TooltipText, Is.EqualTo("last base control"));
            Assert.That(label.TooltipText, Is.EqualTo("selector list"));

            root.Classes.Add("scope");
            label.Classes.Remove("primary");
            Assert.That(button.TooltipText, Is.EqualTo("scoped button"));
            Assert.That(label.TooltipText, Is.EqualTo("qualified label"));
        }

        [Test]
        public void Selectors_UseExtensiblePseudoStateProvider()
        {
            var control = new SelectorStateProbe { TooltipText = "base" };
            using var attachment = StyleEngine.Attach(control, new[] { CreateStyle("SelectorStateProbe:selected", "selected") });

            Assert.That(control.TooltipText, Is.EqualTo("base"));
            control.SetSelected(true);
            Assert.That(control.TooltipText, Is.EqualTo("selected"));
            control.SetSelected(false);
            Assert.That(control.TooltipText, Is.EqualTo("base"));
        }

        [Test]
        public void PseudoStateChangesOnlyRecheckDependentSelectors()
        {
            using var context = new UIContext { FrameDiagnosticsEnabled = true };
            var root = new Control();
            var ancestor = new SelectorStateProbe();
            var probe = new CountingSelectorProbe { TooltipText = "initial" };
            ancestor.AddChild(probe);
            root.AddChild(ancestor);
            using var styles = StyleEngine.Attach(root, new[]
            {
                CreateStyle("CountingSelectorProbe:hover", "hovered"),
                CreateStyle("SelectorStateProbe:not(:selected) CountingSelectorProbe, Button:focus", "unselected parent")
            });
            context.Add(root);
            context.TakeFrameDiagnostics();

            ancestor.SetCurrent(true);
            Assert.That(context.TakeFrameDiagnostics().StyleEvaluation.Count, Is.Zero);
            Assert.That(probe.TooltipText, Is.EqualTo("unselected parent"));

            probe.PseudoStateQueryCount = 0;
            ancestor.SetSelected(true);
            Assert.That(probe.PseudoStateQueryCount, Is.Zero);
            Assert.That(probe.TooltipText, Is.EqualTo("initial"));
            ancestor.SetSelected(false);
            Assert.That(probe.TooltipText, Is.EqualTo("unselected parent"));
        }

        [Test]
        public void ReplacingPseudoStateSourceRechecksSelectedAndCurrent()
        {
            var source = new SelectorStateProbe();
            var other = new SelectorStateProbe();
            var content = new Control { TooltipText = "base" };
            using var styles = StyleEngine.Attach(content, new[]
            {
                CreateStyle("Control:selected", "selected"),
                CreateStyle("Control:current", "current")
            });
            source.SetSelected(true);
            other.SetCurrent(true);

            content.PseudoStateSource = source;
            Assert.That(content.TooltipText, Is.EqualTo("selected"));
            content.PseudoStateSource = other;
            Assert.That(content.TooltipText, Is.EqualTo("current"));
            other.SetCurrent(false);
            Assert.That(content.TooltipText, Is.EqualTo("base"));
            other.SetCurrent(true);
            content.PseudoStateSource = null;
            Assert.That(content.TooltipText, Is.EqualTo("base"));
        }

        [Test]
        public void Selectors_TrackEffectiveDisabledAndFocusWithinStates()
        {
            using var context = new UIContext();
            var root = new Control { Name = "Root", TooltipText = "base" };
            var button = new Button { FocusMode = FocusMode.All, TooltipText = "base" };
            root.AddChild(button);
            using var attachment = StyleEngine.Attach(root, new[]
            {
                CreateStyle("#Root:focus-within", "focused"),
                CreateStyle("Button:disabled", "disabled"),
            });
            context.Add(root);

            context.SetFocus(button);
            Assert.That(root.TooltipText, Is.EqualTo("focused"));
            root.Enabled = false;
            Assert.That(button.TooltipText, Is.EqualTo("disabled"));
            root.Enabled = true;
            Assert.That(button.TooltipText, Is.EqualTo("base"));
            context.SetFocus(null);
            Assert.That(root.TooltipText, Is.EqualTo("base"));
        }

        [Test]
        public void Styles_TrackTypedAdaptiveConditionsFromContextEvents()
        {
            using var context = new UIContext
            {
                ViewportSize = new Vector2(900, 600),
                DisplayScale = 1,
                ThemeVariant = ThemeVariant.Light,
                InputModality = InputModality.Pointer,
            };
            var control = new Button { TooltipText = "base" };
            var style = CreateStyle("Button", "adaptive");
            style.Condition = new AdaptiveCondition
            {
                MaxViewportWidth = 720,
                DisplayScale = 2,
                ThemeVariant = ThemeVariant.Dark,
                InputModality = InputModality.Touch,
            };
            using var attachment = StyleEngine.Attach(control, new[] { style });
            context.Add(control);

            Assert.That(control.TooltipText, Is.EqualTo("base"));
            context.ViewportSize = new Vector2(720, 600);
            context.DisplayScale = 2;
            context.ThemeVariant = ThemeVariant.Dark;
            context.InputModality = InputModality.Touch;
            Assert.That(control.TooltipText, Is.EqualTo("adaptive"));
            context.ViewportSize = new Vector2(721, 600);
            Assert.That(control.TooltipText, Is.EqualTo("base"));
        }

        [Test]
        public void AdaptiveChangesSkipStaticStylesAndRespectNewConditions()
        {
            using var context = new UIContext { FrameDiagnosticsEnabled = true };
            var button = new Button { TooltipText = "default" };
            var style = CreateStyle("Button", "base rule");
            using var attachment = StyleEngine.Attach(button, new[] { style });
            context.Add(button);
            Assert.That(button.TooltipText, Is.EqualTo("base rule"));
            context.TakeFrameDiagnostics();

            context.DisplayScale = 2;
            Assert.That(context.TakeFrameDiagnostics().StyleEvaluation.Count, Is.Zero);

            style.Condition = new AdaptiveCondition { DisplayScale = 2 };
            context.DisplayScale = 1;
            Assert.That(button.TooltipText, Is.EqualTo("default"));
            context.DisplayScale = 2;
            Assert.That(button.TooltipText, Is.EqualTo("base rule"));

            context.DisplayScale = 1;
            style.Condition = null;
            context.DisplayScale = 1.5f;
            Assert.That(button.TooltipText, Is.EqualTo("base rule"));
        }

        [Test]
        public void StyleMatchChecksSubjectPseudoStateOnce()
        {
            var probe = new CountingSelectorProbe();
            using var attachment = StyleEngine.Attach(probe, new[] { CreateStyle("CountingSelectorProbe:not(:disabled)", "enabled") });
            Assert.That(probe.TooltipText, Is.EqualTo("enabled"));
            Assert.That(probe.PseudoStateQueryCount, Is.EqualTo(1));
        }

        [Test]
        public void Selectors_MatchDirectVisualChildrenAndCompoundNegation()
        {
            var root = new Control();
            root.Classes.Add("scope");
            var direct = new Button { TooltipText = "base" };
            var excluded = new Button { TooltipText = "base" };
            excluded.Classes.Add("overflow");
            var wrapper = new Control();
            var nested = new Button { TooltipText = "base" };
            root.AddChild(direct);
            root.AddChild(excluded);
            root.AddChild(wrapper);
            wrapper.AddChild(nested);

            using var attachment = StyleEngine.Attach(root, new[] { CreateStyle("Control.scope > Button:not(.overflow)", "matched") });

            Assert.Multiple(() =>
            {
                Assert.That(direct.TooltipText, Is.EqualTo("matched"));
                Assert.That(excluded.TooltipText, Is.EqualTo("base"));
                Assert.That(nested.TooltipText, Is.EqualTo("base"));
            });
        }

        [Test]
        public void RemovingDeepTree_RechecksEachDescendantWithoutRepeatedSubtreeWalks()
        {
            var root = new Control();
            var panel = new Control();
            var parent = panel;
            for (int depth = 0; depth < 24; depth++)
            {
                var child = new Control();
                parent.AddChild(child);
                parent = child;
            }
            var probe = new CountingSelectorProbe { TooltipText = "base" };
            parent.AddChild(probe);
            root.Classes.Add("screen");
            root.AddChild(panel);
            using var styles = StyleEngine.Attach(root, new[]
            {
                CreateStyle(".screen CountingSelectorProbe", "styled"),
                CreateStyle("CountingSelectorProbe:hover", "hovered")
            });
            Assert.That(probe.TooltipText, Is.EqualTo("styled"));

            probe.PseudoStateQueryCount = 0;
            root.RemoveChild(panel);
            Assert.That(probe.PseudoStateQueryCount, Is.LessThanOrEqualTo(2));
            Assert.That(probe.TooltipText, Is.EqualTo("base"));
            root.AddChild(panel);
            Assert.That(probe.TooltipText, Is.EqualTo("styled"));
        }

        private static Style CreateStyle(string selector, string value)
        {
            var style = new Style(selector);
            style.Setters.Add(new StyleSetter<string>(TooltipProperty, value));
            return style;
        }

        private sealed class TemplateStyleProbe : TemplatedControl { }
        private sealed class OuterTemplateProbe : TemplatedControl { }
        private sealed class InnerTemplateProbe : TemplatedControl { }
        private sealed class CountingSelectorProbe : Control
        {
            public int PseudoStateQueryCount { get; set; }
            public override bool IsPseudoStateActive(string state)
            {
                PseudoStateQueryCount++;
                return base.IsPseudoStateActive(state);
            }
        }
        private sealed class SelectorStateProbe : Control
        {
            public void SetSelected(bool selected) => SetPseudoState("selected", selected);
            public void SetCurrent(bool current) => SetPseudoState("current", current);
        }
    }
}
