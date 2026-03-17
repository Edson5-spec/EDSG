using Microsoft.AspNetCore.Mvc;

namespace EDSG.Controllers {
    [Route("images")]
    public class PlaceholderController : Controller {
        [HttpGet("placeholder.jpg")]
        public IActionResult Placeholder(int width = 400, int height = 300, string text = "Sem Imagem") {
            string svg = $@"<svg width=""{width}"" height=""{height}"" xmlns=""http://www.w3.org/2000/svg"">
                <rect width=""100%"" height=""100%"" fill=""#667eea""/>
                <rect width=""100%"" height=""100%"" fill=""url(#g)""/>
                <defs>
                    <linearGradient id=""g"" x1=""0%"" y1=""0%"" x2=""100%"" y2=""100%"">
                        <stop stop-color=""#667eea"" offset=""0%""/>
                        <stop stop-color=""#764ba2"" offset=""100%""/>
                    </linearGradient>
                </defs>
                <text x=""50%"" y=""50%"" font-family=""Arial, sans-serif"" font-size=""24"" 
                      fill=""white"" text-anchor=""middle"" dy="".3em"" font-weight=""bold"">
                    {text}
                </text>
            </svg>";

            return Content(svg, "image/svg+xml");
        }

        [HttpGet("video-placeholder.jpg")]
        public IActionResult VideoPlaceholder(int width = 400, int height = 300) {
            string svg = $@"<svg width=""{width}"" height=""{height}"" xmlns=""http://www.w3.org/2000/svg"">
                <rect width=""100%"" height=""100%"" fill=""#ef4444""/>
                <rect width=""100%"" height=""100%"" fill=""url(#g)""/>
                <defs>
                    <linearGradient id=""g"" x1=""0%"" y1=""0%"" x2=""100%"" y2=""100%"">
                        <stop stop-color=""#ef4444"" offset=""0%""/>
                        <stop stop-color=""#b91c1c"" offset=""100%""/>
                    </linearGradient>
                </defs>
                <text x=""50%"" y=""45%"" font-family=""Arial, sans-serif"" font-size=""24"" 
                      fill=""white"" text-anchor=""middle"" dy="".3em"" font-weight=""bold"">
                    VÍDEO
                </text>
                <circle cx=""50%"" cy=""55%"" r=""25"" fill=""white"" fill-opacity=""0.3""/>
                <polygon points=""190,160 210,175 190,190"" fill=""white"" transform=""translate(0, -30)""/>
            </svg>";

            return Content(svg, "image/svg+xml");
        }

        [HttpGet("pdf-placeholder.jpg")]
        public IActionResult PdfPlaceholder(int width = 400, int height = 300) {
            string svg = $@"<svg width=""{width}"" height=""{height}"" xmlns=""http://www.w3.org/2000/svg"">
                <rect width=""100%"" height=""100%"" fill=""#f59e0b""/>
                <rect width=""100%"" height=""100%"" fill=""url(#g)""/>
                <defs>
                    <linearGradient id=""g"" x1=""0%"" y1=""0%"" x2=""100%"" y2=""100%"">
                        <stop stop-color=""#f59e0b"" offset=""0%""/>
                        <stop stop-color=""#b45309"" offset=""100%""/>
                    </linearGradient>
                </defs>
                <text x=""50%"" y=""45%"" font-family=""Arial, sans-serif"" font-size=""24"" 
                      fill=""white"" text-anchor=""middle"" dy="".3em"" font-weight=""bold"">
                    PDF
                </text>
                <rect x=""180"" y=""150"" width=""40"" height=""50"" fill=""white"" fill-opacity=""0.3"" rx=""4""/>
            </svg>";

            return Content(svg, "image/svg+xml");
        }
    }
}