using Villsource.BuzMag.MasterData.Contracts.Constants;

namespace Villsource.BuzMag.MasterData.Data.Seed;

internal sealed record IsoRegionSeed(
    string CountryAlpha2,
    string Code,
    string Name,
    string InternationalName,
    RegionType RegionType,
    string? PostalCodePrefix,
    int SortOrder);

/// <summary>
/// Complete ISO 3166-2:TH subdivision catalog: Bangkok (TH-10), Pattaya (TH-S), and all 76 provinces.
/// </summary>
internal static class IsoThaiRegionCatalog
{
    internal static IReadOnlyList<IsoRegionSeed> All { get; } =
    [
        // Bangkok & Special Administrative Areas
        new("TH", "TH-10", "กรุงเทพมหานคร", "Bangkok", RegionType.Municipality, "10", 1),
        new("TH", "TH-S", "เมืองพัทยา", "Pattaya", RegionType.Municipality, "20150", 78),

        // Central & Eastern Region (TH-11..TH-27)
        new("TH", "TH-11", "สมุทรปราการ", "Samut Prakan", RegionType.Province, "10", 2),
        new("TH", "TH-12", "นนทบุรี", "Nonthaburi", RegionType.Province, "11", 3),
        new("TH", "TH-13", "ปทุมธานี", "Pathum Thani", RegionType.Province, "12", 4),
        new("TH", "TH-14", "พระนครศรีอยุธยา", "Phra Nakhon Si Ayutthaya", RegionType.Province, "13", 5),
        new("TH", "TH-15", "อ่างทอง", "Ang Thong", RegionType.Province, "14", 6),
        new("TH", "TH-16", "ลพบุรี", "Lop Buri", RegionType.Province, "15", 7),
        new("TH", "TH-17", "สิงห์บุรี", "Sing Buri", RegionType.Province, "16", 8),
        new("TH", "TH-18", "ชัยนาท", "Chai Nat", RegionType.Province, "17", 9),
        new("TH", "TH-19", "สระบุรี", "Saraburi", RegionType.Province, "18", 10),
        new("TH", "TH-20", "ชลบุรี", "Chon Buri", RegionType.Province, "20", 11),
        new("TH", "TH-21", "ระยอง", "Rayong", RegionType.Province, "21", 12),
        new("TH", "TH-22", "จันทบุรี", "Chanthaburi", RegionType.Province, "22", 13),
        new("TH", "TH-23", "ตราด", "Trat", RegionType.Province, "23", 14),
        new("TH", "TH-24", "ฉะเชิงเทรา", "Chachoengsao", RegionType.Province, "24", 15),
        new("TH", "TH-25", "ปราจีนบุรี", "Prachin Buri", RegionType.Province, "25", 16),
        new("TH", "TH-26", "นครนายก", "Nakhon Nayok", RegionType.Province, "26", 17),
        new("TH", "TH-27", "สระแก้ว", "Sa Kaeo", RegionType.Province, "27", 18),

        // Northeastern Region (TH-30..TH-49)
        new("TH", "TH-30", "นครราชสีมา", "Nakhon Ratchasima", RegionType.Province, "30", 19),
        new("TH", "TH-31", "บุรีรัมย์", "Buri Ram", RegionType.Province, "31", 20),
        new("TH", "TH-32", "สุรินทร์", "Surin", RegionType.Province, "32", 21),
        new("TH", "TH-33", "ศรีสะเกษ", "Si Sa Ket", RegionType.Province, "33", 22),
        new("TH", "TH-34", "อุบลราชธานี", "Ubon Ratchathani", RegionType.Province, "34", 23),
        new("TH", "TH-35", "ยโสธร", "Yasothon", RegionType.Province, "35", 24),
        new("TH", "TH-36", "ชัยภูมิ", "Chaiyaphum", RegionType.Province, "36", 25),
        new("TH", "TH-37", "อำนาจเจริญ", "Amnat Charoen", RegionType.Province, "37", 26),
        new("TH", "TH-38", "บึงกาฬ", "Bueng Kan", RegionType.Province, "38", 27),
        new("TH", "TH-39", "หนองบัวลำภู", "Nong Bua Lam Phu", RegionType.Province, "39", 28),
        new("TH", "TH-40", "ขอนแก่น", "Khon Kaen", RegionType.Province, "40", 29),
        new("TH", "TH-41", "อุดรธานี", "Udon Thani", RegionType.Province, "41", 30),
        new("TH", "TH-42", "เลย", "Loei", RegionType.Province, "42", 31),
        new("TH", "TH-43", "หนองคาย", "Nong Khai", RegionType.Province, "43", 32),
        new("TH", "TH-44", "มหาสารคาม", "Maha Sarakham", RegionType.Province, "44", 33),
        new("TH", "TH-45", "ร้อยเอ็ด", "Roi Et", RegionType.Province, "45", 34),
        new("TH", "TH-46", "กาฬสินธุ์", "Kalasin", RegionType.Province, "46", 35),
        new("TH", "TH-47", "สกลนคร", "Sakon Nakhon", RegionType.Province, "47", 36),
        new("TH", "TH-48", "นครพนม", "Nakhon Phanom", RegionType.Province, "48", 37),
        new("TH", "TH-49", "มุกดาหาร", "Mukdahan", RegionType.Province, "49", 38),

        // Northern Region (TH-50..TH-67)
        new("TH", "TH-50", "เชียงใหม่", "Chiang Mai", RegionType.Province, "50", 39),
        new("TH", "TH-51", "ลำพูน", "Lamphun", RegionType.Province, "51", 40),
        new("TH", "TH-52", "ลำปาง", "Lampang", RegionType.Province, "52", 41),
        new("TH", "TH-53", "อุตรดิตถ์", "Uttaradit", RegionType.Province, "53", 42),
        new("TH", "TH-54", "แพร่", "Phrae", RegionType.Province, "54", 43),
        new("TH", "TH-55", "น่าน", "Nan", RegionType.Province, "55", 44),
        new("TH", "TH-56", "พะเยา", "Phayao", RegionType.Province, "56", 45),
        new("TH", "TH-57", "เชียงราย", "Chiang Rai", RegionType.Province, "57", 46),
        new("TH", "TH-58", "แม่ฮ่องสอน", "Mae Hong Son", RegionType.Province, "58", 47),
        new("TH", "TH-60", "นครสวรรค์", "Nakhon Sawan", RegionType.Province, "60", 48),
        new("TH", "TH-61", "อุทัยธานี", "Uthai Thani", RegionType.Province, "61", 49),
        new("TH", "TH-62", "กำแพงเพชร", "Kamphaeng Phet", RegionType.Province, "62", 50),
        new("TH", "TH-63", "ตาก", "Tak", RegionType.Province, "63", 51),
        new("TH", "TH-64", "สุโขทัย", "Sukhothai", RegionType.Province, "64", 52),
        new("TH", "TH-65", "พิษณุโลก", "Phitsanulok", RegionType.Province, "65", 53),
        new("TH", "TH-66", "พิจิตร", "Phichit", RegionType.Province, "66", 54),
        new("TH", "TH-67", "เพชรบูรณ์", "Phetchabun", RegionType.Province, "67", 55),

        // Western Region (TH-70..TH-77)
        new("TH", "TH-70", "ราชบุรี", "Ratchaburi", RegionType.Province, "70", 56),
        new("TH", "TH-71", "กาญจนบุรี", "Kanchanaburi", RegionType.Province, "71", 57),
        new("TH", "TH-72", "สุพรรณบุรี", "Suphan Buri", RegionType.Province, "72", 58),
        new("TH", "TH-73", "นครปฐม", "Nakhon Pathom", RegionType.Province, "73", 59),
        new("TH", "TH-74", "สมุทรสาคร", "Samut Sakhon", RegionType.Province, "74", 60),
        new("TH", "TH-75", "สมุทรสงคราม", "Samut Songkhram", RegionType.Province, "75", 61),
        new("TH", "TH-76", "เพชรบุรี", "Phetchaburi", RegionType.Province, "76", 62),
        new("TH", "TH-77", "ประจวบคีรีขันธ์", "Prachuap Khiri Khan", RegionType.Province, "77", 63),

        // Southern Region (TH-80..TH-96)
        new("TH", "TH-80", "นครศรีธรรมราช", "Nakhon Si Thammarat", RegionType.Province, "80", 64),
        new("TH", "TH-81", "กระบี่", "Krabi", RegionType.Province, "81", 65),
        new("TH", "TH-82", "พังงา", "Phang Nga", RegionType.Province, "82", 66),
        new("TH", "TH-83", "ภูเก็ต", "Phuket", RegionType.Province, "83", 67),
        new("TH", "TH-84", "สุราษฎร์ธานี", "Surat Thani", RegionType.Province, "84", 68),
        new("TH", "TH-85", "ระนอง", "Ranong", RegionType.Province, "85", 69),
        new("TH", "TH-86", "ชุมพร", "Chumphon", RegionType.Province, "86", 70),
        new("TH", "TH-90", "สงขลา", "Songkhla", RegionType.Province, "90", 71),
        new("TH", "TH-91", "สตูล", "Satun", RegionType.Province, "91", 72),
        new("TH", "TH-92", "ตรัง", "Trang", RegionType.Province, "92", 73),
        new("TH", "TH-93", "พัทลุง", "Phatthalung", RegionType.Province, "93", 74),
        new("TH", "TH-94", "ปัตตานี", "Pattani", RegionType.Province, "94", 75),
        new("TH", "TH-95", "ยะลา", "Yala", RegionType.Province, "95", 76),
        new("TH", "TH-96", "นราธิวาส", "Narathiwat", RegionType.Province, "96", 77)
    ];
}
