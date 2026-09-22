using UnityEngine;

public sealed class ChapterDefinition
{
    public readonly string Certificate, Title, Background, Elite, Boss, PromotionMap, PromotionBoss;
    public readonly string[] Monsters;
    public ChapterDefinition(string certificate, string title, string background, string monsters, string elite, string boss, string promotionMap, string promotionBoss)
    {
        Certificate = certificate + " 청소 기술자격증";
        Title = title; Background = background; Monsters = monsters.Split(',');
        Elite = elite; Boss = boss; PromotionMap = promotionMap; PromotionBoss = promotionBoss;
    }
}

public static class ChapterCatalog
{
    public const int MapInterval = 50;
    public static readonly ChapterDefinition[] All = {
        new ChapterDefinition("정식", "자격시험장", "먼지 창고", "먼지콩,종이쪼가리", "먼지반장", "창고 먼지더미", "초급 실기시험장", "먼지뭉치 먼지콩"),
        new ChapterDefinition("5급", "골목 청소", "주택가 골목", "휴지뭉치,캔콩,껌방울", "봉투대장", "골목 쓰레기왕 봉투팡", "세척 실기시험장", "끈적대장 껌덕지"),
        new ChapterDefinition("4급", "배수로 청소", "도시 하수도", "물때방울,머리카락뭉치,비누찌꺼기", "배수관 집게", "배수관 포식자 막힘턱", "중앙 배수시험장", "하수구의 왕 꾸정물"),
        new ChapterDefinition("3급", "폐건물 청소", "곰팡이 폐건물", "포자콩,벽지유령,먼지박쥐", "곰팡이 수문장", "폐건물 주인 벽곰팡", "격리 방역시험장", "곰팡이 군주 포자독"),
        new ChapterDefinition("2급", "공업지대 청소", "폐유 공장", "기름방울,녹슨나사,폐필터", "폐유 작업반장", "폐유 압축기 오일프레스", "고온 세척시험장", "기름때 철갑수 유막돈"),
        new ChapterDefinition("1급", "도시 대청소", "폐기물 처리시설", "고철통통,전선뭉치,분진봇", "압축 쓰레기병", "중앙 처리기 크러셔", "자동화 청소시험장", "폭주 청소병기 싹쓸이 MK.Ⅰ"),
        new ChapterDefinition("국가 권력급", "오염 재난", "국가 봉쇄 매립지", "자각한 폐기물,오염 드론,폐차괴물", "자아를 가진 고철장군", "차원균열체 제로더스트", "국가재난 정화구역", "재난폐기물 거신 매립왕"),
        new ChapterDefinition("왕실 공인", "이세계 왕국", "오염된 왕궁", "저주걸레,촛농슬라임,먼지시종", "녹슨 근위갑주", "왕궁 오염집사 더스트웰", "왕실 기사 시험회랑", "왕궁의 저주받은 갑주 때기사"),
        new ChapterDefinition("제국 특급", "마도 제국", "제국 마도공장", "마력찌꺼기,잿가루정령,폐마석", "오염 마도골렘", "마력폐수 거인 슬러지온", "제국 대소각로", "제국 소각로의 심장 잿불황제"),
        new ChapterDefinition("세계수 정화", "세계수 구조", "병든 세계수", "독이끼,포자요정,썩은씨앗", "부패 수목수호자", "검은 수액 여왕 멜라", "세계수 뿌리 심장부", "뿌리먹는 역병충 니드웜"),
        new ChapterDefinition("용왕 인정", "용의 성역", "용골 산맥", "재비늘,유황방울,그을음도마뱀", "비늘갑옷 와이번", "유황둥지 주인 애쉬혼", "용왕의 탈피 둥지", "천년 묵은 때의 용 스케일드라"),
        new ChapterDefinition("마계 제패", "마계 추적", "마계 폐기물 황야", "저주폐기물,악취임프,폐마도구", "분리수거 악마기사", "악취대공 스텐치", "마왕성 폐기물 왕좌", "폐기물 마왕 오물바알"),
        new ChapterDefinition("천계 공인", "천계 추적", "빛바랜 천상도시", "빛먼지,먹구름정령,검은깃털", "얼룩진 성역파수꾼", "먹구름 성수 니무스", "타락한 천사의 성소", "빛바랜 대천사 아스테리온"),
        new ChapterDefinition("신격", "오염의 근원", "부패한 신전", "부패사도,오염성물,역병향로", "부패의 대사제", "오염의 신탁자 모르투스", "부패신의 신좌", "부패의 신 세프티온"),
        new ChapterDefinition("차원 정화", "버려진 세계", "차원 잔해 회랑", "차원파편,시간찌꺼기,균열벌레", "폐세계의 감시자", "균열 수문장 리프트모어", "세계 폐기장", "차원폐기체 널 이터"),
        new ChapterDefinition("창세", "최초의 청소", "창세 이전의 공백", "원초얼룩,혼돈방울,별가루껍질", "혼돈의 청소방해자", "혼돈 잔재 오메가더스트", "최초의 얼룩이 남은 자리", "최초의 오염 — 원초의 티끌"),
    };
    public static ChapterDefinition Get(int chapter) => All[Mathf.Clamp(chapter, 0, All.Length - 1)];
    public static Color Tint(int chapter) => Color.HSVToRGB((0.07f + chapter * 0.063f) % 1f, .28f, 1f);
    public static string MapName(ChapterProgress progress)
    {
        var chapter = Get(progress.Chapter);
        if (progress.Mode == EncounterMode.Promotion) return chapter.PromotionMap;
        if (progress.Mode == EncounterMode.ChapterBoss) return chapter.Background + " · 오염 중심부";
        string[] districts = { "외곽", "진입로", "심층부", "중심 구역" };
        return chapter.Background + " · " + districts[(progress.Stage - 1) / MapInterval];
    }
}
