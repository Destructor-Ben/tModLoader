using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader.UI;
using Terraria.UI;
using Terraria.UI.Chat;

namespace Terraria.ModLoader.Config.UI;

public abstract class ConfigElement<T> : ConfigElement
{
	public virtual new T Value {
		get => (T)base.Value;
		set => base.Value = value;
	}
}

public abstract class ConfigElement : UIElement
{
	public ConfigField Field { get; private set; }
	public ModConfig Config => Field.Config;

	public object Value {
		get => Field.Value;
		set {
			Field.Value = value;
			ConfigManager.CurrentConfigUI?.OnConfigModified();
		}
	}

	private Color backgroundColor; // TODO inherit parent object color?

	public const int flashRate = 120;
	public bool Flashing { get; set; }

	protected Asset<Texture2D> PlayTexture { get; set; } = Main.Assets.Request<Texture2D>("Images/UI/ButtonPlay");
	protected Asset<Texture2D> DeleteTexture { get; set; } = Main.Assets.Request<Texture2D>("Images/UI/ButtonDelete");
	protected Asset<Texture2D> PlusTexture { get; set; } = UICommon.ButtonPlusTexture;
	//protected Texture2D UpArrowTexture { get; set; } = Texture2D.FromStream(Main.instance.GraphicsDevice, Assembly.GetExecutingAssembly().GetManifestResourceStream("Terraria.ModLoader.Config.UI.ButtonIncrement.png"));
	//protected Texture2D DownArrowTexture { get; set; } = Texture2D.FromStream(Main.instance.GraphicsDevice, Assembly.GetExecutingAssembly().GetManifestResourceStream("Terraria.ModLoader.Config.UI.ButtonDecrement.png"));
	protected Asset<Texture2D> UpDownTexture { get; set; } = UICommon.ButtonUpDownTexture;
	protected Asset<Texture2D> CollapsedTexture { get; set; } = UICommon.ButtonCollapsedTexture;
	protected Asset<Texture2D> ExpandedTexture { get; set; } = UICommon.ButtonExpandedTexture;

	// Attributes
	protected LabelKeyAttribute LabelAttribute;
	protected string Label;
	protected TooltipKeyAttribute TooltipAttribute;
	protected BackgroundColorAttribute BackgroundColorAttribute;
	protected RangeAttribute RangeAttribute;
	protected IncrementAttribute IncrementAttribute;
	protected JsonDefaultValueAttribute JsonDefaultValueAttribute;
	// Etc
	protected bool NullAllowed { get; set; }
	protected internal Func<string> TextDisplayFunction { get; set; }
	protected Func<string> TooltipFunction { get; set; }
	protected bool DrawLabel { get; set; } = true;
	protected bool ReloadRequired { get; set; }
	protected bool ShowReloadRequiredTooltip { get; set; }
	protected object OldValue { get; set; }
	protected bool ValueChanged => !ObjectHelpers.ObjectEquals(OldValue, GetObject());

	public ConfigElement()
	{
		Width.Set(0f, 1f);
		Height.Set(30f, 0f);
		backgroundColor = UICommon.DefaultUIBlue;
	}

	/// <summary>
	/// Bind must always be called after the ctor and serves to facilitate a convenient inheritance workflow for custom ConfigElemets from mods.
	/// </summary>
	public void Bind(ConfigField field)
	{
		Field = field;
		OnBind();
	}

	public virtual void OnBind()
	{
		LabelAttribute = Field.GetAttribute<LabelKeyAttribute>();
		Label = ConfigManager.GetLocalizedLabel(Field.Member);
		// Potential TODO if highly requested: Support interpolating value itself into label.
		TextDisplayFunction = () => Label;

		TooltipAttribute = Field.GetAttribute<TooltipKeyAttribute>();
		string tooltip = ConfigManager.GetLocalizedTooltip(Field.Member);
		if (tooltip != null) {
			TooltipFunction = () => tooltip;
		}

		BackgroundColorAttribute = Field.GetAttribute<BackgroundColorAttribute>();

		if (BackgroundColorAttribute != null) {
			backgroundColor = BackgroundColorAttribute.Color;
		}

		RangeAttribute = Field.GetAttribute<RangeAttribute>();
		IncrementAttribute = Field.GetAttribute<IncrementAttribute>();
		NullAllowed = Field.GetAttribute<NullAllowedAttribute>() != null;
		JsonDefaultValueAttribute = Field.GetAttribute<JsonDefaultValueAttribute>();
		ShowReloadRequiredTooltip = Field.GetAttribute<ReloadRequiredAttribute>() != null;

		if (ShowReloadRequiredTooltip && !Field.InCollection && Field.Parent is null) {
			// Default ModConfig.NeedsReload logic currently only checks members of the ModConfig class, this mirrors that logic.
			ReloadRequired = true;
			// We need to check against the value in the load time config, not the value at the time of binding.
			ModConfig loadTimeConfig = ConfigManager.GetLoadTimeConfig(Config.Mod, Config.Name);
			OldValue = Field.Member.GetValue(loadTimeConfig);
		}
	}

	// TODO: remove in future
	protected virtual void SetObject(object value)
	{
		Field.Value = value;
	}

	// TODO: remove in future
	protected virtual object GetObject()
	{
		return Field.Value;
	}

	protected override void DrawSelf(SpriteBatch spriteBatch)
	{
		base.DrawSelf(spriteBatch);
		CalculatedStyle dimensions = base.GetDimensions();
		float settingsWidth = dimensions.Width + 1f;
		Vector2 vector = new Vector2(dimensions.X, dimensions.Y);
		Vector2 baseScale = new Vector2(0.8f);
		Color color = IsMouseHovering ? Color.White : Color.White;

		if (!Field.Member.CanWrite)
			color = Color.Gray;

		//color = Color.Lerp(color, Color.White, base.IsMouseHovering ? 1f : 0f);
		Color panelColor = base.IsMouseHovering ? backgroundColor : backgroundColor.MultiplyRGBA(new Color(180, 180, 180));
		Vector2 position = vector;

		if (Flashing) {
			float ratio = Utils.Turn01ToCyclic010(((ConfigManager.CurrentConfigUI.UpdateCount % flashRate) / (float)flashRate)) * 0.5f + 0.5f;
			panelColor = Color.Lerp(panelColor, Color.White, MathF.Pow(ratio, 2));
		}

		DrawPanel2(spriteBatch, position, TextureAssets.SettingsPanel.Value, settingsWidth, dimensions.Height, panelColor);

		if (DrawLabel) {
			position.X += 8f;
			position.Y += 8f;

			string label = TextDisplayFunction();
			if (ReloadRequired && ValueChanged) {
				label += " - [c/FF0000:" + Language.GetTextValue("tModLoader.ModReloadRequired") + "]";
			}

			// TODO: Support chat tag hover?
			ChatManager.DrawColorCodedStringWithShadow(spriteBatch, FontAssets.ItemStack.Value, label, position, color, 0f, Vector2.Zero, baseScale, settingsWidth, 2f);
		}

		if (IsMouseHovering && TooltipFunction != null) {
			string tooltip = TooltipFunction();

			// TODO - Add line for default value?

			if (ShowReloadRequiredTooltip) {
				tooltip += string.IsNullOrEmpty(tooltip) ? "" : "\n";
				tooltip += $"[c/{Color.Orange.Hex3()}:" + Language.GetTextValue("tModLoader.ModReloadRequiredMemberTooltip") + "]";
			}

			ConfigManager.CurrentConfigUI.ConfigElementTooltip = tooltip;
		}
	}

	public override void MouseOver(UIMouseEvent evt)
	{
		base.MouseOver(evt);
		Flashing = false;
	}

	public static void DrawPanel2(SpriteBatch spriteBatch, Vector2 position, Texture2D texture, float width, float height, Color color)
	{
		// left edge
		//	spriteBatch.Draw(texture, position, new Rectangle(0, 0, 2, texture.Height), color);
		//	spriteBatch.Draw(texture, new Vector2(position.X + 2, position.Y), new Rectangle(2, 0, texture.Width - 4, texture.Height), color, 0f, Vector2.Zero, new Vector2((width - 4) / (texture.Width - 4), (height - 4) / (texture.Height - 4)), SpriteEffects.None, 0f);
		//	spriteBatch.Draw(texture, new Vector2(position.X + width - 2, position.Y), new Rectangle(texture.Width - 2, 0, 2, texture.Height), color);

		//width and height include border
		spriteBatch.Draw(texture, position + new Vector2(0, 2), new Rectangle(0, 2, 1, 1), color, 0, Vector2.Zero, new Vector2(2, height - 4), SpriteEffects.None, 0f);
		spriteBatch.Draw(texture, position + new Vector2(width - 2, 2), new Rectangle(0, 2, 1, 1), color, 0, Vector2.Zero, new Vector2(2, height - 4), SpriteEffects.None, 0f);
		spriteBatch.Draw(texture, position + new Vector2(2, 0), new Rectangle(2, 0, 1, 1), color, 0, Vector2.Zero, new Vector2(width - 4, 2), SpriteEffects.None, 0f);
		spriteBatch.Draw(texture, position + new Vector2(2, height - 2), new Rectangle(2, 0, 1, 1), color, 0, Vector2.Zero, new Vector2(width - 4, 2), SpriteEffects.None, 0f);

		spriteBatch.Draw(texture, position + new Vector2(2, 2), new Rectangle(2, 2, 1, 1), color, 0, Vector2.Zero, new Vector2(width - 4, (height - 4) / 2), SpriteEffects.None, 0f);
		spriteBatch.Draw(texture, position + new Vector2(2, 2 + ((height - 4) / 2)), new Rectangle(2, 16, 1, 1), color, 0, Vector2.Zero, new Vector2(width - 4, (height - 4) / 2), SpriteEffects.None, 0f);
	}
}

internal class HeaderElement : UIElement
{
	private readonly string header;

	public HeaderElement(string header)
	{
		this.header = header;
		Vector2 size = ChatManager.GetStringSize(FontAssets.ItemStack.Value, this.header, Vector2.One, 532); // TODO: Max Width can't be known at this time.
		Width.Set(0f, 1f);
		Height.Set(size.Y + 6, 0f);
	}

	protected override void DrawSelf(SpriteBatch spriteBatch)
	{
		base.DrawSelf(spriteBatch);

		CalculatedStyle dimensions = base.GetDimensions();
		float settingsWidth = dimensions.Width + 1f;
		Vector2 position = new Vector2(dimensions.X, dimensions.Y) + new Vector2(8);

		spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle((int)dimensions.X + 10, (int)dimensions.Y + (int)dimensions.Height - 2, (int)dimensions.Width - 20, 1), Color.LightGray);

		ChatManager.DrawColorCodedStringWithShadow(spriteBatch, FontAssets.ItemStack.Value, header, position, Color.White, 0f, Vector2.Zero, new Vector2(1f), settingsWidth - 20, 2f);
	}
}
