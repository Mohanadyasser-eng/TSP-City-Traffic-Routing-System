using System.Text.Json;                 
using System.Text.Json.Serialization;

namespace TSP_City_Traffic_Routing_System
{
    public partial class Form1 : Form
    {
        public class edges
        {
            [JsonPropertyName("to")]
            public int to;

            [JsonPropertyName("distance_km")]
            public double? weight;
        }

        public class vertices
        {
            [JsonPropertyName("id")]
            public int id;

            [JsonPropertyName("name")]
            public string name;

            [JsonPropertyName("edges")]
            public List<edges> edges = new List<edges>();

            public int x;
            public int y;
        }

        public class GraphData
        {
            [JsonPropertyName("vertices")]
            public List<vertices> vertices = new List<vertices>();
        }


        public List<vertices> cities = new List<vertices>();


        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            string filePath = Path.Combine(
               AppContext.BaseDirectory,
               "egypt_governorates_distances.json"
           );

            string json = File.ReadAllText(filePath);

            var options = new JsonSerializerOptions
            {
                IncludeFields = true,
                PropertyNameCaseInsensitive = true
            };

            GraphData data = JsonSerializer.Deserialize<GraphData>(json, options);

            cities = data.vertices;

            var sb = new System.Text.StringBuilder();

            foreach (var city in cities)
            {
                sb.AppendLine(city.name);

                foreach (var edge in city.edges)
                {
                    string toName = cities.First(c => c.id == edge.to).name;
                    sb.AppendLine($"    -> {toName}: {edge.weight} km");
                }

                sb.AppendLine();
            }

            MessageBox.Show(sb.ToString(), "Cities and Edges");
        }
    }
}
