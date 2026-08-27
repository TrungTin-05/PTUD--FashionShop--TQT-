using Microsoft.AspNetCore.Http;

namespace FashionShop___TQT.Helpers
{
    public class MyTool
    {
        public static string UploadImageToFolder(
            IFormFile myfile,
            string folder)
        {
            var originalFileName = Path.GetFileName(myfile.FileName);

            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "Images",
                folder,
                originalFileName);

            using (var newFile = new FileStream(
                filePath,
                FileMode.Create))
            {
                myfile.CopyTo(newFile);
            }

            return originalFileName;
        }
    }
}
