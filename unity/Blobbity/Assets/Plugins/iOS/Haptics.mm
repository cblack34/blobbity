#import <UIKit/UIKit.h>

extern "C" void BlobbityHaptic(int strong)
{
    static UIImpactFeedbackGenerator *light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    static UIImpactFeedbackGenerator *heavy = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    UIImpactFeedbackGenerator *generator = strong ? heavy : light;
    [generator impactOccurred];
    [generator prepare];
}
