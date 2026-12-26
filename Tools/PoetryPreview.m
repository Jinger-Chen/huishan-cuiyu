// Finder entry for testing scene 07 without modifying the signed Unity player.
#import <Foundation/Foundation.h>
#import <unistd.h>

int main(void)
{
    @autoreleasepool {
        NSBundle *launcher = NSBundle.mainBundle;
        NSString *playerName = [launcher objectForInfoDictionaryKey:@"GardenPlayerName"];
        NSURL *player = [[launcher.bundleURL URLByDeletingLastPathComponent]
                         URLByAppendingPathComponent:playerName isDirectory:YES];
        execl("/usr/bin/open", "open", "-n", player.fileSystemRepresentation,
              "--args", "-garden-fresh-preview", "-garden-preview-poetry", (char *)NULL);
        return 1;
    }
}
