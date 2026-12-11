namespace MudExtensions.Docs
{
    /// <summary>
    /// Sample data for the examples: cities with their continent and country.
    /// </summary>
    public static class WorldCities
    {
        /// <summary>
        /// The city of every item, as a key, and its continent.
        /// </summary>
        public static IReadOnlyDictionary<string, string> World { get; } = Data
            .SelectMany(continent => continent.Cities.Select(x => (x.City, continent.Continent)))
            .ToDictionary(x => x.City, x => x.Continent);

        /// <summary>
        /// The city of every item, as a key, and its country.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Countries { get; } = Data
            .SelectMany(continent => continent.Cities)
            .ToDictionary(x => x.City, x => x.Country);

        // A property that is evaluated on demand, because the initializers above run before a field declared below them.
        static (string Continent, (string City, string Country)[] Cities)[] Data =>
        [
            ("Europe",
            [
                ("Amsterdam", "Netherlands"), ("Athens", "Greece"), ("Barcelona", "Spain"), ("Belgrade", "Serbia"), ("Berlin", "Germany"),
                ("Brussels", "Belgium"), ("Bucharest", "Romania"), ("Budapest", "Hungary"), ("Copenhagen", "Denmark"), ("Dublin", "Ireland"),
                ("Edinburgh", "United Kingdom"), ("Helsinki", "Finland"), ("Istanbul", "Turkey"), ("Kyiv", "Ukraine"), ("Lisbon", "Portugal"),
                ("London", "United Kingdom"), ("Madrid", "Spain"), ("Milan", "Italy"), ("Munich", "Germany"), ("Oslo", "Norway"),
                ("Paris", "France"), ("Prague", "Czechia"), ("Rome", "Italy"), ("Stockholm", "Sweden"), ("Vienna", "Austria"),
                ("Warsaw", "Poland"), ("Zurich", "Switzerland"),
                ("Antwerp", "Belgium"), ("Bratislava", "Slovakia"), ("Bern", "Switzerland"), ("Cologne", "Germany"), ("Frankfurt", "Germany"),
                ("Geneva", "Switzerland"), ("Hamburg", "Germany"), ("Krakow", "Poland"), ("Ljubljana", "Slovenia"), ("Lyon", "France"),
                ("Manchester", "United Kingdom"), ("Marseille", "France"), ("Naples", "Italy"), ("Porto", "Portugal"), ("Reykjavik", "Iceland"),
                ("Riga", "Latvia"), ("Sofia", "Bulgaria"), ("Tallinn", "Estonia"), ("Vilnius", "Lithuania"), ("Zagreb", "Croatia")
            ]),
            ("Asia",
            [
                ("Bangkok", "Thailand"), ("Beijing", "China"), ("Dhaka", "Bangladesh"), ("Dubai", "United Arab Emirates"), ("Hanoi", "Vietnam"),
                ("Hong Kong", "China"), ("Jakarta", "Indonesia"), ("Karachi", "Pakistan"), ("Kolkata", "India"), ("Kuala Lumpur", "Malaysia"),
                ("Manila", "Philippines"), ("Mumbai", "India"), ("New Delhi", "India"), ("Osaka", "Japan"), ("Riyadh", "Saudi Arabia"),
                ("Seoul", "South Korea"), ("Shanghai", "China"), ("Singapore", "Singapore"), ("Taipei", "Taiwan"), ("Tehran", "Iran"),
                ("Tel Aviv", "Israel"), ("Tokyo", "Japan"),
                ("Abu Dhabi", "United Arab Emirates"), ("Almaty", "Kazakhstan"), ("Amman", "Jordan"), ("Baghdad", "Iraq"), ("Bangalore", "India"),
                ("Busan", "South Korea"), ("Chennai", "India"), ("Colombo", "Sri Lanka"), ("Doha", "Qatar"), ("Guangzhou", "China"),
                ("Ho Chi Minh City", "Vietnam"), ("Islamabad", "Pakistan"), ("Kabul", "Afghanistan"), ("Kathmandu", "Nepal"), ("Kyoto", "Japan"),
                ("Lahore", "Pakistan"), ("Phnom Penh", "Cambodia"), ("Shenzhen", "China"), ("Tashkent", "Uzbekistan"), ("Ulaanbaatar", "Mongolia")
            ]),
            ("North America",
            [
                ("Atlanta", "United States"), ("Boston", "United States"), ("Chicago", "United States"), ("Dallas", "United States"), ("Denver", "United States"),
                ("Havana", "Cuba"), ("Houston", "United States"), ("Los Angeles", "United States"), ("Mexico City", "Mexico"), ("Miami", "United States"),
                ("Montreal", "Canada"), ("New York", "United States"), ("Panama City", "Panama"), ("San Francisco", "United States"), ("Seattle", "United States"),
                ("Toronto", "Canada"), ("Vancouver", "Canada"), ("Washington", "United States"),
                ("Austin", "United States"), ("Calgary", "Canada"), ("Detroit", "United States"), ("Guatemala City", "Guatemala"), ("Kingston", "Jamaica"),
                ("Las Vegas", "United States"), ("Minneapolis", "United States"), ("Nashville", "United States"), ("New Orleans", "United States"), ("Ottawa", "Canada"),
                ("Philadelphia", "United States"), ("Phoenix", "United States"), ("Portland", "United States"), ("San Diego", "United States"), ("San Jose", "Costa Rica"),
                ("San Juan", "Puerto Rico"), ("Santo Domingo", "Dominican Republic")
            ]),
            ("South America",
            [
                ("Bogota", "Colombia"), ("Buenos Aires", "Argentina"), ("Caracas", "Venezuela"), ("Lima", "Peru"), ("Montevideo", "Uruguay"),
                ("Quito", "Ecuador"), ("Rio de Janeiro", "Brazil"), ("Santiago", "Chile"), ("Sao Paulo", "Brazil"),
                ("Asuncion", "Paraguay"), ("Belo Horizonte", "Brazil"), ("Brasilia", "Brazil"), ("Cartagena", "Colombia"), ("Cordoba", "Argentina"),
                ("Cusco", "Peru"), ("Guayaquil", "Ecuador"), ("La Paz", "Bolivia"), ("Medellin", "Colombia"), ("Salvador", "Brazil"),
                ("Valparaiso", "Chile")
            ]),
            ("Africa",
            [
                ("Accra", "Ghana"), ("Addis Ababa", "Ethiopia"), ("Algiers", "Algeria"), ("Cairo", "Egypt"), ("Cape Town", "South Africa"),
                ("Casablanca", "Morocco"), ("Dakar", "Senegal"), ("Johannesburg", "South Africa"), ("Kinshasa", "DR Congo"), ("Lagos", "Nigeria"),
                ("Nairobi", "Kenya"), ("Tunis", "Tunisia"),
                ("Abidjan", "Ivory Coast"), ("Abuja", "Nigeria"), ("Antananarivo", "Madagascar"), ("Dar es Salaam", "Tanzania"), ("Durban", "South Africa"),
                ("Harare", "Zimbabwe"), ("Kampala", "Uganda"), ("Khartoum", "Sudan"), ("Kigali", "Rwanda"), ("Luanda", "Angola"),
                ("Lusaka", "Zambia"), ("Maputo", "Mozambique"), ("Marrakesh", "Morocco"), ("Tripoli", "Libya"), ("Windhoek", "Namibia")
            ]),
            ("Oceania",
            [
                ("Auckland", "New Zealand"), ("Brisbane", "Australia"), ("Melbourne", "Australia"), ("Perth", "Australia"), ("Suva", "Fiji"),
                ("Sydney", "Australia"), ("Wellington", "New Zealand"),
                ("Adelaide", "Australia"), ("Apia", "Samoa"), ("Canberra", "Australia"), ("Christchurch", "New Zealand"), ("Darwin", "Australia"),
                ("Hobart", "Australia"), ("Noumea", "New Caledonia"), ("Papeete", "French Polynesia"), ("Port Moresby", "Papua New Guinea")
            ])
        ];
    }
}
