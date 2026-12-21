namespace CafeApplication.Models
{
    public sealed record CafeBranchLocation(
        string Name,
        string Address,
        double Latitude,
        double Longitude);

    public sealed record DeliveryZonePreset(
        string Name,
        string DefaultAddress,
        double Latitude,
        double Longitude);

    public sealed class DeliveryQuote
    {
        public string AssignedBranchName { get; set; } = string.Empty;
        public string AssignedBranchAddress { get; set; } = string.Empty;
        public double BranchLatitude { get; set; }
        public double BranchLongitude { get; set; }
        public double CustomerLatitude { get; set; }
        public double CustomerLongitude { get; set; }
        public string DetectedArea { get; set; } = string.Empty;
        public decimal DistanceKm { get; set; }
        public int EstimatedMinutes { get; set; }
        public decimal DeliveryFee { get; set; }
        public bool IsFreeDelivery { get; set; }
    }

    public static class DeliveryLocationService
    {
        public const decimal FreeDeliveryThreshold = 800m;
        public const decimal BaseDeliveryFee = 45m;
        public const decimal PerKmRate = 12m;

        public static IReadOnlyList<CafeBranchLocation> Branches { get; } = new[]
        {
            new CafeBranchLocation("CafeBrew Flagship Roastery", "Pioneer Avenue, General Santos City", 6.1126, 125.1717),
            new CafeBranchLocation("CafeBrew Downtown Espresso Bar", "Santiago Boulevard, General Santos City", 6.1158, 125.1820),
            new CafeBranchLocation("CafeBrew Veranza Terrace", "J. Catolico Sr. Avenue, General Santos City", 6.1204, 125.1895)
        };

        public static IReadOnlyList<DeliveryZonePreset> Presets { get; } = new[]
        {
            new DeliveryZonePreset("Dadiangas North (Pioneer Ave)", "Pioneer Ave, Brgy. Dadiangas North, General Santos City", 6.1142, 125.1725),
            new DeliveryZonePreset("Dadiangas South (Plaza / Port)", "Magsaysay Ave, Brgy. Dadiangas South, General Santos City", 6.1088, 125.1730),
            new DeliveryZonePreset("Dadiangas East (Santiago Blvd)", "Santiago Blvd, Brgy. Dadiangas East, General Santos City", 6.1155, 125.1832),
            new DeliveryZonePreset("Dadiangas West (Makar Rd)", "P. Acharon Blvd, Brgy. Dadiangas West, General Santos City", 6.1108, 125.1635),
            new DeliveryZonePreset("Lagao (Veranza / KCC Area)", "J. Catolico Sr. Ave, Brgy. Lagao, General Santos City", 6.1220, 125.1935),
            new DeliveryZonePreset("City Heights (National Hwy)", "National Highway, Brgy. City Heights, General Santos City", 6.1282, 125.1745),
            new DeliveryZonePreset("San Isidro (NLSA Rd)", "NLSA Road, Brgy. San Isidro, General Santos City", 6.1365, 125.1865),
            new DeliveryZonePreset("Bula (Coastal Road)", "Bulaong Rd, Brgy. Bula, General Santos City", 6.1072, 125.1920),
            new DeliveryZonePreset("Calumpang (National Hwy)", "National Highway, Brgy. Calumpang, General Santos City", 6.0985, 125.1510),
            new DeliveryZonePreset("Apopong (Mabuhay / Hwy)", "National Highway, Brgy. Apopong, General Santos City", 6.1245, 125.1495),
            new DeliveryZonePreset("Fatima (MSU Campus Area)", "2nd Road, Brgy. Fatima, General Santos City", 6.0825, 125.1340)
        };

        public static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371.0;
            double dLat = DegreesToRadians(lat2 - lat1);
            double dLon = DegreesToRadians(lon2 - lon1);
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

        public static DeliveryZonePreset FindNearestPreset(double lat, double lng)
        {
            return Presets
                .OrderBy(p => CalculateDistanceKm(lat, lng, p.Latitude, p.Longitude))
                .First();
        }

        public static DeliveryQuote CalculateQuote(double customerLat, double customerLng, decimal orderSubtotal)
        {
            CafeBranchLocation nearest = Branches
                .OrderBy(b => CalculateDistanceKm(customerLat, customerLng, b.Latitude, b.Longitude))
                .First();

            double rawKm = CalculateDistanceKm(customerLat, customerLng, nearest.Latitude, nearest.Longitude);
            decimal roadKm = Math.Round((decimal)Math.Max(0.4, rawKm * 1.28), 2);
            int etaMinutes = Math.Clamp((int)Math.Ceiling(14.0 + (double)roadKm * 4.5), 15, 65);
            bool free = orderSubtotal >= FreeDeliveryThreshold;
            decimal fee = free ? 0m : Math.Round(BaseDeliveryFee + roadKm * PerKmRate, 0);

            var nearestArea = FindNearestPreset(customerLat, customerLng);

            return new DeliveryQuote
            {
                AssignedBranchName = nearest.Name,
                AssignedBranchAddress = nearest.Address,
                BranchLatitude = nearest.Latitude,
                BranchLongitude = nearest.Longitude,
                CustomerLatitude = Math.Round(customerLat, 5),
                CustomerLongitude = Math.Round(customerLng, 5),
                DetectedArea = nearestArea.Name,
                DistanceKm = roadKm,
                EstimatedMinutes = etaMinutes,
                DeliveryFee = fee,
                IsFreeDelivery = free
            };
        }

        private static double DegreesToRadians(double deg) => deg * (Math.PI / 180.0);
    }
}
