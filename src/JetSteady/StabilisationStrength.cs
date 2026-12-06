using System.ComponentModel.DataAnnotations;

namespace JetSteady
{
    /// <summary>
    /// Percentage of the jetpack's thrust used against the wind. LaunchPad draws an enum setting as a
    /// drop-down labelled with the Display names.
    /// </summary>
    public enum StabilisationStrength
    {
        [Display(Name = "Light (25%)", ShortName = "Light (25%)")]
        Light = 25,

        [Display(Name = "Medium (50%)", ShortName = "Medium (50%)")]
        Medium = 50,

        [Display(Name = "Strong (75%)", ShortName = "Strong (75%)")]
        Strong = 75,

        [Display(Name = "Maximum (100%)", ShortName = "Maximum (100%)")]
        Maximum = 100,
    }
}
