namespace ricaun.RevitTest.Console.Revit.Utils
{
    internal static class MetadataVariable
    {
        /// <summary>
        /// The metadata variable for the vendor ID of the RevitTest application, text format is used.
        /// </summary>
        public static string VendorId => "ricaun.RevitTest.Application.VendorId";
        /// <summary>
        /// The metadata variable for the add-in ID of the RevitTest application, GUID format is used.
        /// </summary>
        public static string AddInId => "ricaun.RevitTest.Application.AddInId";
        /// <summary>
        /// The metadata variable for the hidden status of the RevitTest application, true or false is used.
        /// </summary>
        public static string Hidden => "ricaun.RevitTest.Application.Hidden";
    }
}