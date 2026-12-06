namespace NTokenizers.Markdown;

/// <summary>
/// Shortcode-to-emoji registry backing <see cref="Metadata.EmojiMetadata.TryGetUnicode"/>.
/// Keys are bare lowercase names (no colons), e.g. <c>smile</c>.
/// </summary>
internal static class EmojiUnicode
{
    private static readonly Dictionary<string, string> Map = new(StringComparer.Ordinal)
    {
        // Faces: happy
        ["smiley"]                   = "😃",      // grinning face with big eyes
        ["smile"]                    = "😄",      // grinning face with smiling eyes
        ["grin"]                     = "😁",      // beaming face with smiling eyes
        ["joy"]                      = "😂",      // face with tears of joy
        ["rofl"]                     = "🤣",      // rolling on the floor laughing
        ["slightly_smiling_face"]    = "🙂",      // slightly smiling face
        ["wink"]                     = "😉",      // winking face
        ["blush"]                    = "😊",      // smiling face with smiling eyes
        ["innocent"]                 = "😇",      // smiling face with halo
        ["heart_eyes"]               = "😍",      // smiling face with heart-eyes
        ["kissing_heart"]            = "😘",      // face blowing a kiss
        ["yum"]                      = "😋",      // face savoring food
        ["relieved"]                 = "😌",      // relieved face
        ["hugs"]                     = "🤗",      // smiling face with open hands
        ["thinking"]                 = "🤔",      // thinking face

        // Faces: unsure, sad, sick
        ["zipper_mouth_face"]        = "🤐",      // zipper-mouth face
        ["neutral_face"]             = "😐",      // neutral face
        ["expressionless"]           = "😑",      // expressionless face
        ["smirk"]                    = "😏",      // smirking face
        ["unamused"]                 = "😒",      // unamused face
        ["roll_eyes"]                = "🙄",      // face with rolling eyes
        ["scream"]                   = "😱",      // face screaming in fear
        ["sweat_smile"]              = "😅",      // grinning face with sweat
        ["disappointed"]             = "😞",      // disappointed face
        ["confused"]                 = "😕",      // confused face
        ["upside_down_face"]         = "🙃",      // upside-down face
        ["dizzy_face"]               = "😵",      // face with crossed-out eyes
        ["exploding_head"]           = "🤯",      // exploding head
        ["flushed"]                  = "😳",      // flushed face
        ["pleading_face"]            = "🥺",      // pleading face
        ["frowning"]                 = "😦",      // frowning face with open mouth
        ["open_mouth"]               = "😮",      // face with open mouth
        ["tired_face"]               = "😫",      // tired face
        ["weary"]                    = "😩",      // weary face
        ["triumph"]                  = "😤",      // face with steam from nose
        ["angry"]                    = "😠",      // angry face
        ["rage"]                     = "😡",      // enraged face
        ["cry"]                      = "😢",      // crying face
        ["sob"]                      = "😭",      // loudly crying face
        ["sleeping"]                 = "😴",      // sleeping face

        // Faces: ill, fantasy and cat faces
        ["mask"]                     = "😷",      // face with medical mask
        ["face_with_thermometer"]    = "🤒",      // face with thermometer
        ["nauseated_face"]           = "🤢",      // nauseated face
        ["sneezing_face"]            = "🤧",      // sneezing face
        ["hot_face"]                 = "🥵",      // hot face
        ["cold_face"]                = "🥶",      // cold face
        ["star_struck"]              = "🤩",      // star-struck
        ["partying_face"]            = "🥳",      // partying face
        ["smiling_imp"]              = "😈",      // smiling face with horns
        ["imp"]                      = "👿",      // angry face with horns
        ["skull"]                    = "💀",      // skull
        ["ghost"]                    = "👻",      // ghost
        ["alien"]                    = "👽",      // alien
        ["robot"]                    = "🤖",      // robot
        ["poop"]                     = "💩",      // pile of poo
        ["smiley_cat"]               = "😺",      // grinning cat
        ["smile_cat"]                = "😸",      // grinning cat with smiling eyes
        ["joy_cat"]                  = "😹",      // cat with tears of joy
        ["heart_eyes_cat"]           = "😻",      // smiling cat with heart-eyes
        ["crying_cat_face"]          = "😿",      // crying cat
        ["pouting_cat"]              = "😾",      // pouting cat
        ["see_no_evil"]              = "🙈",      // see-no-evil monkey
        ["hear_no_evil"]             = "🙉",      // hear-no-evil monkey
        ["speak_no_evil"]            = "🙊",      // speak-no-evil monkey

        // Hearts and love
        ["heart"]                    = "❤️",       // red heart
        ["orange_heart"]             = "🧡",      // orange heart
        ["yellow_heart"]             = "💛",      // yellow heart
        ["green_heart"]              = "💚",      // green heart
        ["blue_heart"]               = "💙",      // blue heart
        ["purple_heart"]             = "💜",      // purple heart
        ["black_heart"]              = "🖤",      // black heart
        ["broken_heart"]             = "💔",      // broken heart
        ["two_hearts"]               = "💕",      // two hearts
        ["heartbeat"]                = "💓",      // beating heart
        ["sparkling_heart"]          = "💖",      // sparkling heart
        ["cupid"]                    = "💘",      // heart with arrow
        ["love_letter"]              = "💌",      // love letter

        // People and body parts
        ["baby"]                     = "👶",      // baby
        ["child"]                    = "🧒",      // child
        ["boy"]                      = "👦",      // boy
        ["girl"]                     = "👧",      // girl
        ["man"]                      = "👨",      // man
        ["woman"]                    = "👩",      // woman
        ["older_man"]                = "👴",      // old man
        ["older_woman"]              = "👵",      // old woman
        ["police_officer"]           = "👮",      // police officer
        ["angel"]                    = "👼",      // baby angel
        ["santa"]                    = "🎅",      // Santa Claus
        ["eyes"]                     = "👀",      // eyes
        ["wave"]                     = "👋",      // waving hand
        ["thumbsup"]                 = "👍",      // thumbs up
        ["thumbsdown"]               = "👎",      // thumbs down
        ["ok_hand"]                  = "👌",      // OK hand
        ["punch"]                    = "👊",      // oncoming fist
        ["fist"]                     = "✊",      // raised fist
        ["raised_hand"]              = "✋",      // raised hand
        ["metal"]                    = "🤘",      // sign of the horns
        ["point_up"]                 = "☝️",       // index pointing up
        ["point_down"]               = "👇",      // backhand index pointing down
        ["muscle"]                   = "💪",      // flexed biceps
        ["handshake"]                = "🤝",      // handshake
        ["pray"]                     = "🙏",      // folded hands

        // Animals and nature
        ["dog"]                      = "🐶",      // dog face
        ["cat"]                      = "🐱",      // cat face
        ["mouse"]                    = "🐭",      // mouse face
        ["rabbit"]                   = "🐰",      // rabbit face
        ["fox_face"]                 = "🦊",      // fox
        ["bear"]                     = "🐻",      // bear
        ["panda_face"]               = "🐼",      // panda
        ["tiger"]                    = "🐯",      // tiger face
        ["lion"]                     = "🦁",      // lion
        ["cow"]                      = "🐮",      // cow face
        ["pig"]                      = "🐷",      // pig face
        ["frog"]                     = "🐸",      // frog
        ["monkey_face"]              = "🐵",      // monkey face
        ["chicken"]                  = "🐔",      // chicken
        ["penguin"]                  = "🐧",      // penguin
        ["bird"]                     = "🐦",      // bird
        ["baby_chick"]               = "🐤",      // baby chick
        ["duck"]                     = "🦆",      // duck
        ["owl"]                      = "🦉",      // owl
        ["wolf"]                     = "🐺",      // wolf
        ["horse"]                    = "🐴",      // horse face
        ["unicorn"]                  = "🦄",      // unicorn
        ["honeybee"]                 = "🐝",      // honeybee
        ["bug"]                      = "🐛",      // bug
        ["butterfly"]                = "🦋",      // butterfly
        ["snake"]                    = "🐍",      // snake
        ["whale"]                    = "🐳",      // spouting whale
        ["dolphin"]                  = "🐬",      // dolphin
        ["fish"]                     = "🐟",      // fish
        ["shark"]                    = "🦈",      // shark
        ["rose"]                     = "🌹",      // rose
        ["sunflower"]                = "🌻",      // sunflower
        ["cherry_blossom"]           = "🌸",      // cherry blossom
        ["tulip"]                    = "🌷",      // tulip
        ["seedling"]                 = "🌱",      // seedling
        ["evergreen_tree"]           = "🌲",      // evergreen tree
        ["cactus"]                   = "🌵",      // cactus
        ["four_leaf_clover"]         = "🍀",      // four leaf clover
        ["maple_leaf"]               = "🍁",      // maple leaf
        ["mushroom"]                 = "🍄",      // mushroom

        // Sky and weather
        ["crescent_moon"]            = "🌙",      // crescent moon
        ["star"]                     = "⭐",      // star
        ["star2"]                    = "🌟",      // glowing star
        ["sparkles"]                 = "✨",      // sparkles
        ["zap"]                      = "⚡",      // high voltage
        ["fire"]                     = "🔥",      // fire
        ["rainbow"]                  = "🌈",      // rainbow
        ["sunny"]                    = "☀️",       // sun
        ["cloud"]                    = "☁️",       // cloud
        ["snowflake"]                = "❄️",       // snowflake
        ["snowman"]                  = "⛄",      // snowman without snow
        ["earth_americas"]           = "🌎",      // globe showing Americas
        ["earth_africa"]             = "🌍",      // globe showing Europe-Africa
        ["earth_asia"]               = "🌏",      // globe showing Asia-Australia

        // Food and drink
        ["apple"]                    = "🍎",      // red apple
        ["green_apple"]              = "🍏",      // green apple
        ["lemon"]                    = "🍋",      // lemon
        ["banana"]                   = "🍌",      // banana
        ["watermelon"]               = "🍉",      // watermelon
        ["grapes"]                   = "🍇",      // grapes
        ["strawberry"]               = "🍓",      // strawberry
        ["pineapple"]                = "🍍",      // pineapple
        ["tomato"]                   = "🍅",      // tomato
        ["carrot"]                   = "🥕",      // carrot
        ["cheese"]                   = "🧀",      // cheese wedge
        ["hamburger"]                = "🍔",      // hamburger
        ["pizza"]                    = "🍕",      // pizza
        ["fries"]                    = "🍟",      // french fries
        ["popcorn"]                  = "🍿",      // popcorn
        ["cookie"]                   = "🍪",      // cookie
        ["cake"]                     = "🍰",      // shortcake
        ["birthday"]                 = "🎂",      // birthday cake
        ["ice_cream"]                = "🍨",      // ice cream
        ["chocolate_bar"]            = "🍫",      // chocolate bar
        ["coffee"]                   = "☕",      // hot beverage
        ["tea"]                      = "🍵",      // teacup without handle
        ["beer"]                     = "🍺",      // beer mug
        ["wine_glass"]               = "🍷",      // wine glass
        ["champagne"]                = "🍾",      // bottle with popping cork

        // Celebration
        ["tada"]                     = "🎉",      // party popper
        ["confetti_ball"]            = "🎊",      // confetti ball
        ["balloon"]                  = "🎈",      // balloon
        ["gift"]                     = "🎁",      // wrapped gift
        ["ribbon"]                   = "🎀",      // ribbon
        ["fireworks"]                = "🎆",      // fireworks
        ["jack_o_lantern"]           = "🎃",      // jack-o-lantern
        ["christmas_tree"]           = "🎄",      // Christmas tree
        ["bell"]                     = "🔔",      // bell
        ["no_bell"]                  = "🔕",      // bell with slash

        // Activity and sports
        ["soccer"]                   = "⚽",      // soccer ball
        ["basketball"]               = "🏀",      // basketball
        ["football"]                 = "🏈",      // american football
        ["baseball"]                 = "⚾",      // baseball
        ["tennis"]                   = "🎾",      // tennis
        ["8ball"]                    = "🎱",      // pool 8 ball
        ["dart"]                     = "🎯",      // bullseye
        ["video_game"]               = "🎮",      // video game
        ["game_die"]                 = "🎲",      // game die
        ["bowling"]                  = "🎳",      // bowling
        ["trophy"]                   = "🏆",      // trophy
        ["golf"]                     = "⛳",      // flag in hole

        // Travel and places
        ["iphone"]                   = "📱",      // mobile phone
        ["computer"]                 = "💻",      // laptop
        ["camera"]                   = "📷",      // camera
        ["movie_camera"]             = "🎥",      // movie camera
        ["headphones"]               = "🎧",      // headphone
        ["musical_note"]             = "🎵",      // musical note
        ["notes"]                    = "🎶",      // musical notes
        ["microphone"]               = "🎤",      // microphone
        ["guitar"]                   = "🎸",      // guitar
        ["rocket"]                   = "🚀",      // rocket
        ["airplane"]                 = "✈️",       // airplane
        ["car"]                      = "🚗",      // automobile
        ["bus"]                      = "🚌",      // bus
        ["ambulance"]                = "🚑",      // ambulance
        ["bike"]                     = "🚲",      // bicycle
        ["house"]                    = "🏠",      // house
        ["office"]                   = "🏢",      // office building
        ["hospital"]                 = "🏥",      // hospital
        ["hotel"]                    = "🏨",      // hotel
        ["school"]                   = "🏫",      // school
        ["factory"]                  = "🏭",      // factory
        ["bank"]                     = "🏦",      // bank

        // Symbols and objects
        ["warning"]                  = "⚠️",      // warning
        ["question"]                 = "❓",      // red question mark
        ["exclamation"]              = "❗",      // red exclamation mark
        ["zzz"]                      = "💤",      // ZZZ
        ["bomb"]                     = "💣",      // bomb
        ["key"]                      = "🔑",      // key
        ["lock"]                     = "🔒",      // locked
        ["unlock"]                   = "🔓",      // unlocked
        ["bulb"]                     = "💡",      // light bulb
        ["ring"]                     = "💍",      // ring
        ["gem"]                      = "💎",      // gem stone
        ["moneybag"]                 = "💰",      // money bag
        ["dollar"]                   = "💵",      // dollar banknote
        ["envelope"]                 = "✉️",       // envelope
    };

    /// <summary>
    /// Resolves a shortcode name to the emoji (a string, since many emoji are
    /// multi-code-point). Returns false for unknown names.
    /// </summary>
    internal static bool TryGetUnicode(string name, out string emoji)
    {
        if (Map.TryGetValue(name, out var result))
        {
            emoji = result;
            return true;
        }

        emoji = string.Empty;
        return false;
    }
}
