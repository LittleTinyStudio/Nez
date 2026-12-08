using Microsoft.Xna.Framework;
using Nez.UI;

namespace Nez.Samples
{
	[SampleScene("UI Showcase", 0)]
	public class UiShowcaseScene : SampleScene
	{
		public override void OnStart()
		{
			base.OnStart();
			ClearColor = new Color(16, 22, 35);
			var skin = Skin.CreateDefaultSkin();

			var layout = Canvas.Stage.AddElement(new Table());
			layout.SetFillParent(true).Top().Left().Pad(24, 24, 16, 176);
			var panel = new Table().Top().Left().Pad(20);
			panel.SetBackground(new PrimitiveDrawable(new Color(27, 38, 57)));
			panel.Defaults().SetFillX().SetExpandX().SetPadBottom(8);
			var scroll = new ScrollPane(panel, skin)
				.SetScrollingDisabled(true, false)
				.SetOverscroll(false, false)
				.SetFadeScrollBars(false);
			layout.Add(scroll).Expand().Fill().MinSize(0, 0).SetMaxWidth(520);

			AddRow(panel, new Label("Player Profile").SetFontScale(2), 36);
			AddRow(panel, new Label("Edit the profile, then review it before applying."), 24);

			var name = new TextField("Explorer", skin).SetMaxLength(24);
			name.SetMessageText("Enter a player name");
			AddRow(panel, new Label("Player name"), 18);
			AddRow(panel, name, 32);

			var accent = new SelectBox<string>(skin);
			accent.SetItems("Mint", "Amber", "Sky");
			AddRow(panel, new Label("Accent color"), 18);
			AddRow(panel, accent, 30);

			var levelLabel = new Label("Energy  65%");
			var level = new Slider(0, 100, 1, false, skin);
			level.SetValue(65);
			var meter = new ProgressBar(0, 100, 1, false, skin).SetValue(65);
			level.OnChanged += value =>
			{
				levelLabel.SetText($"Energy  {value:0}%");
				meter.SetValue(value);
			};
			void UpdateAccent(string selected)
			{
				var color = selected switch
				{
					"Amber" => new Color(255, 193, 95),
					"Sky" => new Color(110, 181, 255),
					_ => new Color(110, 226, 174)
				};
				levelLabel.SetColor(color);
				meter.SetColor(color);
			}
			accent.OnChanged += UpdateAccent;
			UpdateAccent(accent.GetSelected());
			AddRow(panel, levelLabel, 18);
			AddRow(panel, level, 24);
			AddRow(panel, meter, 18);

			var showMeter = new CheckBox("Show energy meter", skin) { IsChecked = true };
			showMeter.OnChanged += enabled => meter.SetIsVisible(enabled);
			AddRow(panel, showMeter, 30);

			var role = new ListBox<string>(skin).SetItems("Scout", "Pilot", "Engineer", "Medic",
				"Navigator", "Archivist", "Cartographer", "Ranger");
			var roleLabel = new Label($"Role  {role.GetSelected()}");
			role.OnChanged += selected => roleLabel.SetText($"Role  {selected}");
			AddRow(panel, roleLabel, 18);
			panel.Add(new ScrollPane(role, skin).SetScrollingDisabled(true, false)
				.SetOverscroll(false, false).SetFadeScrollBars(false)).Height(104);
			panel.Row();

			var status = new Label("No profile applied yet.").SetWrap(true);
			var review = new TextButton("Review profile", skin);
			name.OnTextChanged += (_, value) => review.SetDisabled(string.IsNullOrWhiteSpace(value));
			void Review()
			{
				var playerName = name.GetText().Trim();
				if (playerName.Length == 0)
					return;

				Canvas.Stage.UnfocusAll();
				var summary = $"{playerName} / {role.GetSelected()}\n"
					+ $"Energy {level.Value:0}% / {accent.GetSelected()} accent\n"
					+ $"Energy meter {(showMeter.IsChecked ? "visible" : "hidden")}";
				ShowReview(skin, summary, () => status.SetText($"Applied profile for {playerName}."));
			}
			review.OnClicked += _ => Review();
			name.OnEnterPressed += _ => Review();
			AddRow(panel, review, 34);
			AddRow(panel, status, 24);
		}

		static void AddRow(Table table, Element element, float minHeight)
		{
			table.Add(element).SetMinHeight(minHeight).Left();
			table.Row();
		}

		void ShowReview(Skin skin, string summary, System.Action apply)
		{
			// A full-stage overlay also blocks pointer input to the sample menu behind the dialog.
			var overlay = Canvas.Stage.AddElement(new Table());
			overlay.SetFillParent(true);
			overlay.SetBackground(new PrimitiveDrawable(new Color(0, 0, 0, 160)));
			overlay.SetTouchable(Touchable.Enabled);
			var dialog = new Dialog("Review Profile", new WindowStyle
			{
				Background = new PrimitiveDrawable(new Color(34, 48, 69))
			});
			dialog.SetMovable(false);
			dialog.Pad(28, 18, 16, 18);
			dialog.AddText(summary);
			var cancel = new TextButton("Cancel", skin);
			var confirm = new TextButton("Apply", skin);
			dialog.GetButtonTable().Add(cancel).Size(90, 30);
			dialog.GetButtonTable().Add(confirm).Size(90, 30);
			cancel.OnClicked += _ => overlay.Remove();
			confirm.OnClicked += _ =>
			{
				apply();
				overlay.Remove();
			};
			overlay.Add(dialog);
		}
	}
}
