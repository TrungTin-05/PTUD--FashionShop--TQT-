using Microsoft.AspNetCore.Http;

namespace FashionShop___TQT.Helpers
{
    public class MyTool
    {
        // Cách làm bám theo Lab 07 của thầy:
        // nhận IFormFile, tạo đường dẫn trong wwwroot/Images/<folder>
        // rồi lưu file và trả về tên file.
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
