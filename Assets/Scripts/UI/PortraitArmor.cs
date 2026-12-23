namespace NotMyCompanion.UI
{
    /// <summary>
    /// 직업별 무장 모습 (기획서 2.2 용병 모습). 같은 직업이면 같은 그림이고, 투구·모자·가면이 얼굴을 모두 가린다.
    /// 그림은 PortraitArtSet.armors에서 가져온다. 그 직업의 그림이 없으면 아무것도 그리지 않는다.
    /// </summary>
    public partial class PortraitView
    {
        /// <summary>직업별 무장 모습을 그린다. 얼굴은 보이지 않는다.</summary>
        public void ShowArmored(string job)
        {
            Clear();

            var art = ArtSet != null ? artSet.Armor(job) : null;
            if (art != null) TopLayer("Armor", art);
        }
    }
}
