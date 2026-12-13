namespace MudExtensions.Docs
{
    /// <summary>
    /// The world's continents, countries, and their capitals,
    /// based on the United Nations M49 classification.
    /// </summary>
    public static class World
    {
        static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

        sealed record Country(string Name, string Code, string Capital)
        {
            /// <summary>
            /// URL of the country's flag in SVG format.
            /// </summary>
            public string FlagUrl => $"https://flagcdn.com/{Code.ToLowerInvariant()}.svg";
        }

        public static IReadOnlyList<string> Continents { get { return _continents.Value; } }

        public static IReadOnlyList<string> Countries { get { return _countries.Value; } }

        public static IReadOnlyList<string> Cities { get { return _cities.Value; } }

        /// <summary>
        /// Gets all countries, optionally filtered by continent.
        /// </summary>
        public static IReadOnlyList<string> GetCountries(string? continent = null) =>
            continent is null ? _countries.Value : _countriesDict.Value.TryGetValue(continent, out var countries) ? countries : [];

        public static string? GetCountryByCity(string city) => CityCountry.TryGetValue(city, out var country) ? country : null;

        public static string? GetCountryByCode(string code) => _countryCodeName.TryGetValue(code, out var country) ? country : null;

        /// <summary>
        /// Gets the capital city for an ISO country code.
        /// </summary>
        public static string? GetCity(string? code) => code is not null && _countryCodeCapital.TryGetValue(code, out var city) ? city : null;

        /// <summary>
        /// Gets all capital cities.
        /// </summary>
        public static IReadOnlyList<string> GetCities() => [.. _cities.Value];

        sealed class CaseInsensitiveTupleComparer : IEqualityComparer<(string? Continent, string? Country)>
        {
            public bool Equals(
                (string? Continent, string? Country) x,
                (string? Continent, string? Country) y) =>
                Comparer.Equals(x.Continent, y.Continent) &&
                Comparer.Equals(x.Country, y.Country);

            public int GetHashCode((string? Continent, string? Country) obj) =>
                HashCode.Combine(
                    obj.Continent is null ? 0 : Comparer.GetHashCode(obj.Continent),
                    obj.Country is null ? 0 : Comparer.GetHashCode(obj.Country));
        }

        static readonly (string Continent, Country[] Countries)[] Data =
        [
            ("Europe",
          [
            new("Albania", "AL", "Tirana"),
            new("Andorra", "AD", "Andorra la Vella"),
            new("Austria", "AT", "Vienna"),
            new("Belarus", "BY", "Minsk"),
            new("Belgium", "BE", "Brussels"),
            new("Bosnia and Herzegovina", "BA", "Sarajevo"),
            new("Bulgaria", "BG", "Sofia"),
            new("Croatia", "HR", "Zagreb"),
            new("Czechia", "CZ", "Prague"),
            new("Denmark", "DK", "Copenhagen"),
            new("Estonia", "EE", "Tallinn"),
            new("Finland", "FI", "Helsinki"),
            new("France", "FR", "Paris"),
            new("Germany", "DE", "Berlin"),
            new("Greece", "GR", "Athens"),
            new("Hungary", "HU", "Budapest"),
            new("Iceland", "IS", "Reykjavik"),
            new("Ireland", "IE", "Dublin"),
            new("Italy", "IT", "Rome"),
            new("Latvia", "LV", "Riga"),
            new("Liechtenstein", "LI", "Vaduz"),
            new("Lithuania", "LT", "Vilnius"),
            new("Luxembourg", "LU", "Luxembourg"),
            new("Malta", "MT", "Valletta"),
            new("Moldova", "MD", "Chisinau"),
            new("Monaco", "MC", "Monaco"),
            new("Montenegro", "ME", "Podgorica"),
            new("Netherlands", "NL", "Amsterdam"),
            new("North Macedonia", "MK", "Skopje"),
            new("Norway", "NO", "Oslo"),
            new("Poland", "PL", "Warsaw"),
            new("Portugal", "PT", "Lisbon"),
            new("Romania", "RO", "Bucharest"),
            new("Russia", "RU", "Moscow"),
            new("San Marino", "SM", "San Marino"),
            new("Serbia", "RS", "Belgrade"),
            new("Slovakia", "SK", "Bratislava"),
            new("Slovenia", "SI", "Ljubljana"),
            new("Spain", "ES", "Madrid"),
            new("Sweden", "SE", "Stockholm"),
            new("Switzerland", "CH", "Bern"),
            new("Ukraine", "UA", "Kyiv"),
            new("United Kingdom", "GB", "London"),
            new("Vatican City", "VA", "Vatican City")
          ]),
          ("Asia",
          [
            new("Afghanistan", "AF", "Kabul"),
            new("Armenia", "AM", "Yerevan"),
            new("Azerbaijan", "AZ", "Baku"),
            new("Bahrain", "BH", "Manama"),
            new("Bangladesh", "BD", "Dhaka"),
            new("Bhutan", "BT", "Thimphu"),
            new("Brunei", "BN", "Bandar Seri Begawan"),
            new("Cambodia", "KH", "Phnom Penh"),
            new("China", "CN", "Beijing"),
            new("Cyprus", "CY", "Nicosia"),
            new("Georgia", "GE", "Tbilisi"),
            new("India", "IN", "New Delhi"),
            new("Indonesia", "ID", "Jakarta"),
            new("Iran", "IR", "Tehran"),
            new("Iraq", "IQ", "Baghdad"),
            new("Israel", "IL", "Jerusalem"),
            new("Japan", "JP", "Tokyo"),
            new("Jordan", "JO", "Amman"),
            new("Kazakhstan", "KZ", "Astana"),
            new("Kuwait", "KW", "Kuwait City"),
            new("Kyrgyzstan", "KG", "Bishkek"),
            new("Laos", "LA", "Vientiane"),
            new("Lebanon", "LB", "Beirut"),
            new("Malaysia", "MY", "Kuala Lumpur"),
            new("Maldives", "MV", "Male"),
            new("Mongolia", "MN", "Ulaanbaatar"),
            new("Myanmar", "MM", "Naypyidaw"),
            new("Nepal", "NP", "Kathmandu"),
            new("North Korea", "KP", "Pyongyang"),
            new("Oman", "OM", "Muscat"),
            new("Pakistan", "PK", "Islamabad"),
            new("Palestine", "PS", "Ramallah"),
            new("Philippines", "PH", "Manila"),
            new("Qatar", "QA", "Doha"),
            new("Saudi Arabia", "SA", "Riyadh"),
            new("Singapore", "SG", "Singapore"),
            new("South Korea", "KR", "Seoul"),
            new("Sri Lanka", "LK", "Sri Jayawardenepura Kotte"),
            new("Syria", "SY", "Damascus"),
            new("Tajikistan", "TJ", "Dushanbe"),
            new("Thailand", "TH", "Bangkok"),
            new("Timor-Leste", "TL", "Dili"),
            new("Turkey", "TR", "Ankara"),
            new("Turkmenistan", "TM", "Ashgabat"),
            new("United Arab Emirates", "AE", "Abu Dhabi"),
            new("Uzbekistan", "UZ", "Tashkent"),
            new("Vietnam", "VN", "Hanoi"),
            new("Yemen", "YE", "Sanaa")
          ]),
          ("North America",
          [
            new("Antigua and Barbuda", "AG", "Saint John's"),
            new("Bahamas", "BS", "Nassau"),
            new("Barbados", "BB", "Bridgetown"),
            new("Belize", "BZ", "Belmopan"),
            new("Canada", "CA", "Ottawa"),
            new("Costa Rica", "CR", "San Jose"),
            new("Cuba", "CU", "Havana"),
            new("Dominica", "DM", "Roseau"),
            new("Dominican Republic", "DO", "Santo Domingo"),
            new("El Salvador", "SV", "San Salvador"),
            new("Grenada", "GD", "Saint George's"),
            new("Guatemala", "GT", "Guatemala City"),
            new("Haiti", "HT", "Port-au-Prince"),
            new("Honduras", "HN", "Tegucigalpa"),
            new("Jamaica", "JM", "Kingston"),
            new("Mexico", "MX", "Mexico City"),
            new("Nicaragua", "NI", "Managua"),
            new("Panama", "PA", "Panama City"),
            new("Saint Kitts and Nevis", "KN", "Basseterre"),
            new("Saint Lucia", "LC", "Castries"),
            new("Saint Vincent and the Grenadines", "VC", "Kingstown"),
            new("Trinidad and Tobago", "TT", "Port of Spain"),
            new("United States", "US", "Washington, D.C.")
          ]),
          ("South America",
          [
            new("Argentina", "AR", "Buenos Aires"),
            new("Bolivia", "BO", "Sucre"),
            new("Brazil", "BR", "Brasilia"),
            new("Chile", "CL", "Santiago"),
            new("Colombia", "CO", "Bogota"),
            new("Ecuador", "EC", "Quito"),
            new("Guyana", "GY", "Georgetown"),
            new("Paraguay", "PY", "Asuncion"),
            new("Peru", "PE", "Lima"),
            new("Suriname", "SR", "Paramaribo"),
            new("Uruguay", "UY", "Montevideo"),
            new("Venezuela", "VE", "Caracas")
          ]),
          ("Africa",
          [
            new("Algeria", "DZ", "Algiers"),
            new("Angola", "AO", "Luanda"),
            new("Benin", "BJ", "Porto-Novo"),
            new("Botswana", "BW", "Gaborone"),
            new("Burkina Faso", "BF", "Ouagadougou"),
            new("Burundi", "BI", "Gitega"),
            new("Cabo Verde", "CV", "Praia"),
            new("Cameroon", "CM", "Yaounde"),
            new("Central African Republic", "CF", "Bangui"),
            new("Chad", "TD", "N'Djamena"),
            new("Comoros", "KM", "Moroni"),
            new("Cote d'Ivoire", "CI", "Yamoussoukro"),
            new("Democratic Republic of the Congo", "CD", "Kinshasa"),
            new("Djibouti", "DJ", "Djibouti"),
            new("Egypt", "EG", "Cairo"),
            new("Equatorial Guinea", "GQ", "Ciudad de la Paz"),
            new("Eritrea", "ER", "Asmara"),
            new("Eswatini", "SZ", "Mbabane"),
            new("Ethiopia", "ET", "Addis Ababa"),
            new("Gabon", "GA", "Libreville"),
            new("Gambia", "GM", "Banjul"),
            new("Ghana", "GH", "Accra"),
            new("Guinea", "GN", "Conakry"),
            new("Guinea-Bissau", "GW", "Bissau"),
            new("Kenya", "KE", "Nairobi"),
            new("Lesotho", "LS", "Maseru"),
            new("Liberia", "LR", "Monrovia"),
            new("Libya", "LY", "Tripoli"),
            new("Madagascar", "MG", "Antananarivo"),
            new("Malawi", "MW", "Lilongwe"),
            new("Mali", "ML", "Bamako"),
            new("Mauritania", "MR", "Nouakchott"),
            new("Mauritius", "MU", "Port Louis"),
            new("Morocco", "MA", "Rabat"),
            new("Mozambique", "MZ", "Maputo"),
            new("Namibia", "NA", "Windhoek"),
            new("Niger", "NE", "Niamey"),
            new("Nigeria", "NG", "Abuja"),
            new("Republic of the Congo", "CG", "Brazzaville"),
            new("Rwanda", "RW", "Kigali"),
            new("Sao Tome and Principe", "ST", "Sao Tome"),
            new("Senegal", "SN", "Dakar"),
            new("Seychelles", "SC", "Victoria"),
            new("Sierra Leone", "SL", "Freetown"),
            new("Somalia", "SO", "Mogadishu"),
            new("South Africa", "ZA", "Pretoria"),
            new("South Sudan", "SS", "Juba"),
            new("Sudan", "SD", "Khartoum"),
            new("Tanzania", "TZ", "Dodoma"),
            new("Togo", "TG", "Lome"),
            new("Tunisia", "TN", "Tunis"),
            new("Uganda", "UG", "Kampala"),
            new("Zambia", "ZM", "Lusaka"),
            new("Zimbabwe", "ZW", "Harare")
          ]),
          ("Oceania",
          [
            new("Australia", "AU", "Canberra"),
            new("Fiji", "FJ", "Suva"),
            new("Kiribati", "KI", "South Tarawa"),
            new("Marshall Islands", "MH", "Majuro"),
            new("Micronesia", "FM", "Palikir"),
            new("Nauru", "NR", "Yaren"),
            new("New Zealand", "NZ", "Wellington"),
            new("Palau", "PW", "Ngerulmud"),
            new("Papua New Guinea", "PG", "Port Moresby"),
            new("Samoa", "WS", "Apia"),
            new("Solomon Islands", "SB", "Honiara"),
            new("Tonga", "TO", "Nuku'alofa"),
            new("Tuvalu", "TV", "Funafuti"),
            new("Vanuatu", "VU", "Port Vila")
          ])
        ];


        static readonly Lazy<IReadOnlyList<string>> _continents = new(() =>
            [.. Data.Select(x => x.Continent).OrderBy(x => x, Comparer)]);

        static readonly Lazy<IReadOnlyList<string>> _countries = new(() =>
            [.. Data.SelectMany(x => x.Countries).Select(c => c.Name).Distinct(Comparer).OrderBy(x => x, Comparer)]);

        static readonly Lazy<IReadOnlyList<string>> _cities = new(() =>
            [.. Data.SelectMany(x => x.Countries).Select(c => c.Capital).Distinct(Comparer).OrderBy(x => x, Comparer)]);


        static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<string>>> _countriesDict = new(() =>
            Data.ToDictionary(
                x => x.Continent,
                x => (IReadOnlyList<string>)[.. x.Countries
                    .Select(c => c.Name)
                    .Distinct(Comparer)
                    .OrderBy(c => c, Comparer)],
                Comparer));


        /// <summary>
        /// The capital city of every country, as a key, and its continent.
        /// </summary>
        public static IReadOnlyDictionary<string, string> CityContinent { get; } = Data
            .SelectMany(x => x.Countries.Select(c => (City: c.Capital, x.Continent)))
            .ToDictionary(x => x.City, x => x.Continent, Comparer);

        /// <summary>
        /// The capital city of every country, as a key, and its country.
        /// </summary>
        public static IReadOnlyDictionary<string, string> CityCountry { get; } = Data
            .SelectMany(x => x.Countries)
            .ToDictionary(x => x.Capital, x => x.Name, Comparer);

        static readonly IReadOnlyDictionary<string, string> _countryCodeName = Data
            .SelectMany(x => x.Countries).OrderBy(x => x.Code)
            .ToDictionary(x => x.Code, x => x.Name, Comparer);

        static readonly IReadOnlyDictionary<string, string> _countryCodeCapital = Data
            .SelectMany(x => x.Countries).OrderBy(x => x.Capital)
            .ToDictionary(x => x.Code, x => x.Capital, Comparer);
    }
}
