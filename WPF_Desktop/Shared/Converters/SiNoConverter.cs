namespace WPF_Desktop.Shared.Converters;

/// <summary>Un booleano como "Sí" o "No", con tilde.</summary>
public class SiNoConverter : BooleanConverter<string>
{
	public SiNoConverter()
	{
		TrueValue = "Sí";
		FalseValue = "No";
	}
}
