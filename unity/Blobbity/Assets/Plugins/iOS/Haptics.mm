#import <UIKit/UIKit.h>
#import <AudioToolbox/AudioToolbox.h>

// 0 light, 1 strong, 2 win: three system buzzes (about 0.4 s each) 0.6 s apart.
extern "C" void BlobbityHaptic(int strength)
{
    if (strength == 2)
    {
        for (int i = 0; i < 3; i++)
        {
            dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(i * 600 * NSEC_PER_MSEC)), dispatch_get_main_queue(), ^{
                AudioServicesPlaySystemSound(kSystemSoundID_Vibrate);
            });
        }
        return;
    }

    static UIImpactFeedbackGenerator *light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    static UIImpactFeedbackGenerator *heavy = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    UIImpactFeedbackGenerator *generator = strength == 0 ? light : heavy;
    [generator impactOccurred];
    [generator prepare];
}
