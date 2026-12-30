#import <UIKit/UIKit.h>

// 0 light, 1 strong, 2 win: three strong knocks 120 ms apart.
extern "C" void BlobbityHaptic(int strength)
{
    static UIImpactFeedbackGenerator *light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    static UIImpactFeedbackGenerator *heavy = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    UIImpactFeedbackGenerator *generator = strength == 0 ? light : heavy;
    int knocks = strength == 2 ? 3 : 1;
    for (int i = 0; i < knocks; i++)
    {
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(i * 120 * NSEC_PER_MSEC)), dispatch_get_main_queue(), ^{
            [generator impactOccurred];
            [generator prepare];
        });
    }
}
