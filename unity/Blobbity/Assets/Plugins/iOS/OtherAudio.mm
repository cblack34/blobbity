#import <AVFoundation/AVFoundation.h>

extern "C" int BlobbityOtherAudioPlaying()
{
    return [AVAudioSession sharedInstance].secondaryAudioShouldBeSilencedHint ? 1 : 0;
}
