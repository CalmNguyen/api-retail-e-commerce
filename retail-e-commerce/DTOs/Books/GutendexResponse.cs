namespace retail_e_commerce.DTOs.Books
{
    public class GutendexResponse
    {
        public int Count { get; set; }
        public string Next { get; set; }
        public string Previous { get; set; }
        public List<GutendexBook> Results { get; set; }
    }
    public class GutendexBook
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public List<GutendexAuthor> Authors { get; set; }
        public List<string> Summaries { get; set; }
        public List<object> Editors { get; set; }
        public List<object> Translators { get; set; }
        public List<string> Subjects { get; set; }
        public List<string> Bookshelves { get; set; }
        public List<string> Languages { get; set; }
        public bool Copyright { get; set; }
        public string Media_Type { get; set; }
        public Dictionary<string, string> Formats { get; set; }
        public int Download_Count { get; set; }
    }

    public class GutendexAuthor
    {
        public string Name { get; set; }
        public int? Birth_Year { get; set; }
        public int? Death_Year { get; set; }
    }
}
